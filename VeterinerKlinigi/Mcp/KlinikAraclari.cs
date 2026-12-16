using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp;

// MCP (Model Context Protocol): bir yapay zekâ asistanının (Claude vb.) uygulamamızı "araç" olarak çağırabilmesi.
// Asistan araç listesini, açıklamaları ve parametreleri okur; kullanıcının isteğine göre doğru aracı seçip çağırır.
// Burada YENİ iş kuralı yok: araçlar REST API gibi aynı servisleri çağırır (çakışma, sahiplik, rol kuralları tek yerde).
[McpServerToolType]
public class KlinikAraclari
{
    private readonly IRandevuService _randevuService;
    private readonly IHizmetService _hizmetService;
    private readonly IEvcilHayvanService _evcilHayvanService;

    // Servisler controller'larda olduğu gibi constructor'dan gelir (her MCP isteği için yeni örnek)
    public KlinikAraclari(IRandevuService randevuService, IHizmetService hizmetService, IEvcilHayvanService evcilHayvanService)
    {
        _randevuService = randevuService;
        _hizmetService = hizmetService;
        _evcilHayvanService = evcilHayvanService;
    }

    // 1) uygun_saatler: herkese açık (giriş gerekmez), sitedeki randevu sayfasında da saatleri herkes görür.
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true, OpenWorld = false)]
    [Description("Belirli bir günde, bir hizmet için randevu alınabilecek veterinerleri ve boş başlangıç saatlerini listeler. " +
                 "Saatler 15 dakikalık adımlarla verilir. Liste boşsa o gün uygun saat yoktur.")]
    public async Task<List<UygunVeterinerDto>> UygunSaatler(
        [Description("Tarih, yyyy-MM-dd biçiminde. Örnek: 2026-12-22")] string tarih,
        [Description("Hizmetin numarası (id). Bilinmiyorsa 0 ver: hata mesajında bütün hizmetler numaralarıyla listelenir.")] int hizmetId,
        [Description("İsteğe bağlı: yalnızca bu veterinerin saatleri")] int? veterinerId = null)
    {
        var gun = TarihOku(tarih);

        if (await _hizmetService.GetirAsync(hizmetId) is null)
        {
            // Yapay zekâ yanlış numara verdiyse doğru seçenekleri görsün ve tekrar denesin
            var hizmetler = await _hizmetService.TumunuGetirAsync();
            var liste = string.Join(", ", hizmetler.Select(h => $"{h.Id} = {h.Ad} ({h.SureDakika} dk, {h.Ucret:0.##} TL)"));
            throw new McpException($"{hizmetId} numaralı hizmet yok. Geçerli hizmetler: {liste}");
        }

        return await _randevuService.UygunVeterinerleriGetirAsync(hizmetId, gun, veterinerId);
    }

    // 2) asi_takvimi: giriş gerekir. Üye yalnızca kendi hayvanlarını, veteriner/admin hepsini görür (6. gündeki kural).
    [McpServerTool(Name = "asi_takvimi", ReadOnly = true, OpenWorld = false)]
    [Description("Sonraki dozu gecikmiş ya da önümüzdeki günlerde yapılması gereken aşıları listeler. " +
                 "Üye yalnızca kendi hayvanlarını görür. KalanGun eksi ise aşı gecikmiştir.")]
    [Authorize]
    public async Task<List<AsiTakvimiDto>> AsiTakvimi(
        ClaimsPrincipal kullanici, // MCP bunu araç parametresi olarak göstermez; giriş yapan kullanıcı otomatik gelir
        [Description("Kaç gün ilerisine bakılsın (1-365). Varsayılan 30.")] int gun = 30,
        [Description("İsteğe bağlı: yalnızca bu evcil hayvanın aşıları")] int? evcilHayvanId = null)
    {
        if (gun < 1 || gun > 365)
        {
            throw new McpException("gun 1 ile 365 arasında olmalıdır.");
        }

        return await _evcilHayvanService.AsiTakvimiAsync(kullanici, gun, evcilHayvanId);
    }

    // 3) randevu_olustur: yalnızca Uye rolü. Veri değiştiren tek araç.
    [McpServerTool(Name = "randevu_olustur", Destructive = false, OpenWorld = false)]
    [Description("Giriş yapan üyenin evcil hayvanı için randevu talebi oluşturur. Randevu 'Bekliyor' durumunda başlar, veteriner onaylar. " +
                 "Önce uygun_saatler ile boş bir saat seçilmelidir.")]
    [Authorize(Roles = Roller.Uye)]
    public async Task<RandevuDto> RandevuOlustur(
        ClaimsPrincipal kullanici,
        [Description("Üyenin evcil hayvanının numarası (id)")] int evcilHayvanId,
        [Description("Hizmet numarası (id)")] int hizmetId,
        [Description("Veteriner numarası (id), uygun_saatler sonucundaki VeterinerId")] int veterinerId,
        [Description("Tarih, yyyy-MM-dd. Örnek: 2026-12-22")] string tarih,
        [Description("Başlangıç saati, HH:mm. uygun_saatler listesindeki saatlerden biri olmalı. Örnek: 10:15")] string saat,
        [Description("İsteğe bağlı: veterinere not (en fazla 500 karakter)")] string? sahipNotu = null)
    {
        var gun = TarihOku(tarih);

        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangicSaati))
        {
            throw new McpException("Saat HH:mm biçiminde olmalıdır, ör. 10:15");
        }

        if (sahipNotu?.Length > 500)
        {
            throw new McpException("Not en fazla 500 karakter olabilir.");
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicZamani = gun.ToDateTime(baslangicSaati),
            SahipNotu = string.IsNullOrWhiteSpace(sahipNotu) ? null : sahipNotu.Trim()
        };

        // Bütün kurallar 7. gündeki servis metodunda: sahiplik, hizmet-hekim eşleşmesi, çakışma, geçmiş saat
        var sonuc = await _randevuService.OlusturAsync(randevu, kullanici);
        if (!sonuc.Basarili)
        {
            var mesaj = sonuc.Hata!;

            // Hayvan bulunamadıysa üyenin kendi hayvanlarını göster (başkasının hayvanı asla listelenmez)
            if (mesaj.StartsWith("Evcil hayvan"))
            {
                var hayvanlar = await _evcilHayvanService.ListeleAsync(kullanici);
                mesaj += hayvanlar.Count == 0
                    ? " Hesabınızda kayıtlı evcil hayvan yok."
                    : " Hayvanlarınız: " + string.Join(", ", hayvanlar.Select(h => $"{h.Id} = {h.Ad}"));
            }

            // McpException'ın mesajı asistana "araç hatası" olarak iletilir; asistan okuyup başka saat deneyebilir
            throw new McpException(mesaj);
        }

        var olusan = await _randevuService.GetirAsync(randevu.Id, kullanici);
        return RandevuDto.Olustur(olusan!);
    }

    private static DateOnly TarihOku(string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            throw new McpException("Tarih yyyy-MM-dd biçiminde olmalıdır, ör. 2026-12-22");
        }

        return gun;
    }
}