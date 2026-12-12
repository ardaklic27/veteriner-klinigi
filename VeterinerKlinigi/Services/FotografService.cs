namespace VeterinerKlinigi.Services;

public class FotografService : IFotografService
{
    private const long MaksimumBoyut = 2 * 1024 * 1024; // 2 MB
    private const string WebKlasoru = "/uploads/hayvanlar/";
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly string _klasor; // Diskteki tam yol: .../wwwroot/uploads/hayvanlar

    public FotografService(IWebHostEnvironment ortam)
    {
        _klasor = Path.Combine(ortam.WebRootPath, "uploads", "hayvanlar");
    }

    public async Task<(string? Yol, string? Hata)> KaydetAsync(IFormFile dosya)
    {
        if (dosya.Length == 0)
        {
            return (null, "Seçilen dosya boş.");
        }

        if (dosya.Length > MaksimumBoyut)
        {
            return (null, "Fotoğraf en fazla 2 MB olabilir.");
        }

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            return (null, "Yalnızca JPG, PNG veya WEBP fotoğraf yüklenebilir.");
        }

        // Uzantı kolayca değiştirilebilir (virus.exe → kedi.jpg). Dosyanın ilk baytlarına bakıp gerçekten resim mi diye kontrol ediyoruz.
        if (!await ResimMiAsync(dosya))
        {
            return (null, "Dosya geçerli bir resim değil.");
        }

        // Kullanıcının verdiği dosya adı hiç kullanılmaz: rastgele, tahmin edilemez bir ad üretilir.
        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        Directory.CreateDirectory(_klasor); // Klasör yoksa oluşturur, varsa bir şey yapmaz

        await using var akis = new FileStream(Path.Combine(_klasor, dosyaAdi), FileMode.CreateNew);
        await dosya.CopyToAsync(akis);

        return (WebKlasoru + dosyaAdi, null); // Veritabanına "/uploads/hayvanlar/abc123.jpg" yazılır
    }

    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol) || !yol.StartsWith(WebKlasoru))
        {
            return;
        }

        // Path.GetFileName yalnızca dosya adını alır; "../../Program.cs" gibi bir yolla klasör dışına çıkılamaz
        var tamYol = Path.Combine(_klasor, Path.GetFileName(yol));
        if (File.Exists(tamYol))
        {
            File.Delete(tamYol);
        }
    }

    private static async Task<bool> ResimMiAsync(IFormFile dosya)
    {
        var baslik = new byte[12];
        await using var akis = dosya.OpenReadStream();
        var okunan = await akis.ReadAtLeastAsync(baslik, baslik.Length, throwOnEndOfStream: false);
        if (okunan < baslik.Length)
        {
            return false;
        }

        var jpg = baslik[0] == 0xFF && baslik[1] == 0xD8 && baslik[2] == 0xFF;
        var png = baslik[0] == 0x89 && baslik[1] == 0x50 && baslik[2] == 0x4E && baslik[3] == 0x47; // ‰PNG
        var webp = baslik[0] == 'R' && baslik[1] == 'I' && baslik[2] == 'F' && baslik[3] == 'F'
                && baslik[8] == 'W' && baslik[9] == 'E' && baslik[10] == 'B' && baslik[11] == 'P';

        return jpg || png || webp;
    }
}