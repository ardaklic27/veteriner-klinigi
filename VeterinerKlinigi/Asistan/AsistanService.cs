using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Asistan;

// 10. gün: site içindeki yapay zekâ asistanı.
//
// Akış (bir soru için):
//   1) Kendi MCP sunucumuza (/mcp) bir MCP İSTEMCİSİ olarak bağlanırız, kullanıcının çereziyle.
//      Böylece MCP sunucusu kullanıcıyı tanır ve yalnızca onun görebileceği araçları listeler (9. gündeki [Authorize]).
//   2) Soruyu ve araç listesini Gemini'ye göndeririz.
//   3) Gemini "şu aracı şu parametrelerle çağır" derse aracı MCP üzerinden çağırır, sonucu Gemini'ye geri veririz.
//   4) Gemini artık araç istemeyip düz metin yazınca o metin kullanıcıya gösterilir.
//
// Yani asistan veritabanına doğrudan dokunmaz: MCP araçları → servis katmanı → veritabanı.
// Claude Desktop ya da MCP Inspector ile aynı araçlar, aynı kurallar.
public class AsistanService : IAsistanService
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private readonly HttpClient _http;
    private readonly GeminiAyarlari _ayarlar;
    private readonly IEvcilHayvanService _evcilHayvanService;
    private readonly IHizmetService _hizmetService;
    private readonly IVeterinerService _veterinerService;
    private readonly ILoggerFactory _loggerFactory;

    public AsistanService(HttpClient http, IOptions<GeminiAyarlari> ayarlar, IEvcilHayvanService evcilHayvanService,
        IHizmetService hizmetService, IVeterinerService veterinerService, ILoggerFactory loggerFactory)
    {
        _http = http;
        _ayarlar = ayarlar.Value;
        _evcilHayvanService = evcilHayvanService;
        _hizmetService = hizmetService;
        _veterinerService = veterinerService;
        _loggerFactory = loggerFactory;
    }

    public async Task<AsistanYaniti> YanitlaAsync(AsistanIstegi istek, ClaimsPrincipal kullanici, Uri mcpAdresi,
        string? cerez, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(_ayarlar.ApiKey))
        {
            return new AsistanYaniti
            {
                Metin = "Asistan henüz ayarlanmamış: Gemini API anahtarı yok. " +
                        "Proje klasöründe şunu çalıştırın: dotnet user-secrets set \"Gemini:ApiKey\" \"ANAHTARINIZ\""
            };
        }

        // 1) MCP istemcisi: kendi sunucumuza kullanıcının çereziyle bağlan
        var tasima = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = mcpAdresi,
            Name = "Site içi asistan",
            AdditionalHeaders = cerez is null ? null : new Dictionary<string, string> { ["Cookie"] = cerez }
        }, _loggerFactory);

        await using var mcp = await McpClient.CreateAsync(tasima, cancellationToken: iptal);
        var araclar = await mcp.ListToolsAsync(cancellationToken: iptal);

        // 2) Gemini'ye gidecek konuşma: önceki mesajlar + yeni soru
        var konusma = new JsonArray();
        foreach (var eski in istek.Gecmis.TakeLast(20))
        {
            konusma.Add(MetinMesaji(eski.Rol, eski.Metin));
        }
        konusma.Add(MetinMesaji("user", istek.Mesaj));

        var istekGovdesi = new JsonObject
        {
            ["systemInstruction"] = new JsonObject
            {
                ["parts"] = new JsonArray(new JsonObject { ["text"] = await SistemTalimatiAsync(kullanici) })
            },
            ["contents"] = konusma,
            ["tools"] = new JsonArray(new JsonObject
            {
                // MCP araçlarını Gemini'nin "function declaration" biçimine çeviriyoruz
                ["functionDeclarations"] = new JsonArray(araclar.Select(a => (JsonNode)new JsonObject
                {
                    ["name"] = a.Name,
                    ["description"] = a.Description,
                    ["parameters"] = SemaDonustur(a.JsonSchema)
                }).ToArray())
            })
        };

        var yanit = new AsistanYaniti();
        var ozet = new StringBuilder(); // araç çağrıları ve sonuçları (sonraki soru için hafıza)

        // 3) Araç döngüsü: Gemini araç istedikçe çağır, sonucu geri ver
        for (var tur = 0; tur <= _ayarlar.EnFazlaAracTuru; tur++)
        {
            var (icerik, hata) = await GeminiyeSorAsync(istekGovdesi, iptal);
            if (hata is not null)
            {
                yanit.Metin = hata;
                return yanit;
            }

            var parcalar = icerik!["parts"]?.AsArray() ?? new JsonArray();
            var cagrilar = parcalar.Where(p => p?["functionCall"] is not null).Select(p => p!["functionCall"]!).ToList();

            if (cagrilar.Count == 0)
            {
                // 4) Araç isteği yok: düz metin cevap. "thought" parçaları modelin iç düşünceleri, gösterilmez.
                yanit.Metin = string.Join("", parcalar
                    .Where(p => p?["text"] is not null && p["thought"]?.GetValue<bool>() != true)
                    .Select(p => p!["text"]!.GetValue<string>())).Trim();
                if (yanit.Metin.Length == 0)
                {
                    yanit.Metin = "Bir cevap oluşturulamadı, sorunuzu farklı sözcüklerle tekrar deneyin.";
                }
                if (ozet.Length > 0)
                {
                    yanit.AracOzeti = ozet.Length > 3000 ? ozet.ToString(0, 3000) + "…]" : ozet.ToString();
                }
                return yanit;
            }

            // Modelin cevabı konuşmaya OLDUĞU GİBİ eklenir (Gemini 3 "thoughtSignature" alanını geri ister)
            konusma.Add(icerik.DeepClone());

            var sonucParcalari = new JsonArray();
            foreach (var cagri in cagrilar)
            {
                var ad = cagri["name"]!.GetValue<string>();
                yanit.KullanilanAraclar.Add(ad);

                var sonucMetni = await AraciCagirAsync(mcp, ad, cagri["args"] as JsonObject, iptal);
                ozet.Append($"[{ad}({cagri["args"]?.ToJsonString()}) sonucu: {sonucMetni}] ");

                var cevap = new JsonObject
                {
                    ["name"] = ad,
                    ["response"] = new JsonObject { ["sonuc"] = sonucMetni }
                };
                if (cagri["id"] is JsonNode id)
                {
                    cevap["id"] = id.DeepClone(); // hangi çağrının cevabı olduğu
                }
                sonucParcalari.Add(new JsonObject { ["functionResponse"] = cevap });
            }
            konusma.Add(new JsonObject { ["role"] = "user", ["parts"] = sonucParcalari });
        }

        yanit.Metin = "İstek çok fazla adım gerektirdi. Lütfen soruyu daha basit parçalara bölün.";
        return yanit;
    }

    // MCP aracını çağırır. Sonuç (ya da hata mesajı) metin olarak döner; Gemini okuyup kullanıcıya anlatır.
    private static async Task<string> AraciCagirAsync(McpClient mcp, string ad, JsonObject? argumanlar, CancellationToken iptal)
    {
        // JSON parametreleri → MCP'nin beklediği sözlük
        var sozluk = new Dictionary<string, object?>();
        if (argumanlar is not null)
        {
            foreach (var (anahtar, deger) in argumanlar)
            {
                sozluk[anahtar] = deger is null ? null : JsonSerializer.Deserialize<JsonElement>(deger.ToJsonString());
            }
        }

        try
        {
            var sonuc = await mcp.CallToolAsync(ad, sozluk, cancellationToken: iptal);
            var metin = string.Join("\n", sonuc.Content.OfType<TextContentBlock>().Select(c => c.Text));
            return sonuc.IsError == true ? "HATA: " + metin : metin;
        }
        catch (Exception ex)
        {
            // Yetkisiz araç, bilinmeyen araç vb. Gemini hatayı görüp kullanıcıya açıklar.
            return "HATA: " + ex.Message;
        }
    }

    // Gemini REST API: generateContent. Dönen değer modelin cevabı (role + parts) ya da kullanıcıya gösterilecek hata.
    private async Task<(JsonNode? Icerik, string? Hata)> GeminiyeSorAsync(JsonObject govde, CancellationToken iptal)
    {
        var adres = $"{_ayarlar.Adres.TrimEnd('/')}/v1beta/models/{_ayarlar.Model}:generateContent";
        var govdeMetni = govde.ToJsonString();

        // Google tarafı geçici olarak yoğunsa (500/503) birkaç saniye bekleyip 2 kez daha dene
        for (var deneme = 1; ; deneme++)
        {
            using var mesaj = new HttpRequestMessage(HttpMethod.Post, adres)
            {
                Content = new StringContent(govdeMetni, Encoding.UTF8, "application/json")
            };
            // Anahtar adres çubuğunda (URL) değil başlıkta gider: loglara düşmez
            mesaj.Headers.Add("x-goog-api-key", _ayarlar.ApiKey);

            using var cevap = await _http.SendAsync(mesaj, iptal);
            var metin = await cevap.Content.ReadAsStringAsync(iptal);
            var kod = (int)cevap.StatusCode;

            if (cevap.IsSuccessStatusCode)
            {
                var icerik = JsonNode.Parse(metin)?["candidates"]?[0]?["content"];
                return icerik is null
                    ? (null, "Gemini boş cevap döndürdü (güvenlik filtresi olabilir). Sorunuzu farklı sözcüklerle deneyin.")
                    : (icerik, null);
            }

            if ((kod == 500 || kod == 503) && deneme < 3)
            {
                await Task.Delay(TimeSpan.FromSeconds(2 * deneme), iptal); // 2 sn, sonra 4 sn
                continue;
            }

            // Her durum kodu için kullanıcının anlayacağı Türkçe açıklama
            return (null, kod switch
            {
                429 => "Gemini ücretsiz kullanım sınırı doldu. Bir dakika sonra tekrar deneyin.",
                500 or 503 => "Gemini şu an çok yoğun (Google tarafında geçici bir sorun). Birkaç saniye sonra aynı mesajı tekrar gönderin.",
                401 or 403 => "Gemini API anahtarı geçersiz ya da yetkisiz. user-secrets'taki Gemini:ApiKey değerini kontrol edin.",
                404 => $"'{_ayarlar.Model}' modeli bulunamadı. appsettings.json'daki Gemini:Model adını kontrol edin.",
                _ => $"Gemini isteği başarısız oldu ({kod}). Lütfen tekrar deneyin."
            });
        }
    }

    // Modele kim olduğunu, bugünün tarihini ve kuralları anlatan talimat
    private async Task<string> SistemTalimatiAsync(ClaimsPrincipal kullanici)
    {
        var bugun = DateTime.Today;
        var rol = kullanici.IsInRole(Roller.Admin) ? "Admin" : kullanici.IsInRole(Roller.Veteriner) ? "Veteriner" : "Üye";

        var sb = new StringBuilder();
        sb.AppendLine("Sen bir veteriner kliniği randevu sisteminin Türkçe konuşan asistanısın.");
        sb.AppendLine($"Bugün {bugun.ToString("yyyy-MM-dd dddd", Tr)}. Kullanıcı: {kullanici.Identity?.Name} (rol: {rol}).");
        sb.AppendLine("Kurallar:");
        sb.AppendLine("- Klinik verisi gereken her soruda araçları kullan; numara (id), saat ya da tarih uydurma.");
        sb.AppendLine("- Tarihleri araçlara yyyy-MM-dd, saatleri HH:mm biçiminde ver. 'Yarın', 'salı' gibi ifadeleri bugüne göre hesapla.");
        sb.AppendLine("- randevu_olustur çağırmadan önce hayvanı, hizmeti, hekimi, tarihi ve saati kullanıcıya yazıp onayını al.");
        sb.AppendLine("- randevu_olustur'da veterinerId olarak saatin listelendiği uygun_saatler sonucundaki VeterinerId'yi kullan. " +
                      "Önceki mesajlardaki [araç sonucu] notlarına bak; emin değilsen önce uygun_saatler'i o hekim için tekrar çağır.");
        sb.AppendLine("- Bir araç HATA döndürürse nedenini kullanıcıya sade bir dille açıkla.");
        sb.AppendLine("- Kullanıcının mesajı belirsiz ya da yazım hatalıysa (ör. '10..0', 'yarn') en olası anlamı tahmin edip sor: " +
                      "\"10:00'ı mı kastettiniz?\" gibi. Tahminle randevu oluşturma, önce onay al.");
        sb.AppendLine("- Klinikle ilgisiz sorularda kibarca yalnızca klinik konularında yardım edebileceğini söyle. Tıbbi teşhis koyma.");
        sb.AppendLine("- Kısa ve net cevap ver. Markdown kullanma (yıldız, kare işareti yok): düz metin yaz, listelerde satır başına '- ' koy.");

        var hizmetler = await _hizmetService.TumunuGetirAsync();
        sb.AppendLine("Hizmetler (id = ad, süre, ücret): " +
            string.Join("; ", hizmetler.Select(h => $"{h.Id} = {h.Ad}, {h.SureDakika} dk, {h.Ucret.ToString("0.##", CultureInfo.InvariantCulture)} TL")));

        var veterinerler = await _veterinerService.TumunuGetirAsync();
        sb.AppendLine("Veterinerler (id = ad, verdiği hizmet id'leri): " +
            string.Join("; ", veterinerler.Select(v => $"{v.Id} = {v.AdSoyad}, hizmetler: {string.Join(",", v.Hizmetler.Select(h => h.Id))}")));

        // Üyenin kendi hayvanları (servis zaten yalnızca kendi hayvanlarını döndürür)
        if (kullanici.IsInRole(Roller.Uye))
        {
            var hayvanlar = await _evcilHayvanService.ListeleAsync(kullanici);
            sb.AppendLine(hayvanlar.Count == 0
                ? "Kullanıcının kayıtlı evcil hayvanı yok; randevu için önce 'Hayvanlarım' sayfasından eklemesi gerekir."
                : "Kullanıcının evcil hayvanları (id = ad, tür): " + string.Join("; ", hayvanlar.Select(h => $"{h.Id} = {h.Ad}, {h.Tur}")));
        }

        return sb.ToString();
    }

    private static JsonObject MetinMesaji(string rol, string metin) => new()
    {
        ["role"] = rol,
        ["parts"] = new JsonArray(new JsonObject { ["text"] = metin })
    };

    // MCP'nin parametre şeması standart JSON Schema. Gemini'nin "parameters" alanı bunun bir alt kümesini kabul ediyor:
    // "type": ["integer", "null"] yerine "type": "integer" + "nullable": true ister, "default" alanını tanımaz.
    private static JsonNode SemaDonustur(JsonElement sema)
    {
        var kok = JsonNode.Parse(sema.GetRawText())!.AsObject();
        if (kok["properties"] is JsonObject ozellikler)
        {
            foreach (var (_, ozellik) in ozellikler)
            {
                if (ozellik is not JsonObject o) continue;
                if (o["type"] is JsonArray tipler)
                {
                    var asilTip = tipler.Select(t => t!.GetValue<string>()).First(t => t != "null");
                    o["type"] = asilTip;
                    o["nullable"] = true;
                }
                o.Remove("default");
            }
        }
        return kok;
    }
}
