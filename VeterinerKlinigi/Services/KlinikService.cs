using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public class KlinikService : IKlinikService
{
    private readonly ApplicationDbContext _db;

    public KlinikService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Klinik>> TumunuGetirAsync()
    {
        return await _db.Klinikler
            .Include(k => k.Hizmetler)
            .Include(k => k.Veterinerler)
            .AsNoTracking()
            .OrderBy(k => k.Ad)
            .ToListAsync();
    }

    public async Task<Klinik?> GetirAsync(int id)
    {
        var klinik = await _db.Klinikler
            .Include(k => k.CalismaSaatleri)
            .Include(k => k.Hizmetler)
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id);

        if (klinik is not null)
        {
            klinik.CalismaSaatleri = klinik.CalismaSaatleri
                .OrderBy(c => Bicim.HaftaSirasi(c.Gun))
                .ToList();
        }

        return klinik;
    }

    public async Task<Klinik> EkleAsync(Klinik klinik)
    {
        // Yeni klinik için varsayılan çalışma saatleri: hafta içi ve cumartesi 09-18, pazar kapalı
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            klinik.CalismaSaatleri.Add(new CalismaSaati
            {
                Gun = gun,
                Acilis = new TimeOnly(9, 0),
                Kapanis = new TimeOnly(18, 0),
                KapaliMi = gun == DayOfWeek.Sunday
            });
        }

        _db.Klinikler.Add(klinik);
        await _db.SaveChangesAsync();
        return klinik;
    }

    public async Task<bool> GuncelleAsync(Klinik klinik)
    {
        var mevcut = await _db.Klinikler.FindAsync(klinik.Id);
        if (mevcut is null)
        {
            return false;
        }

        mevcut.Ad = klinik.Ad;
        mevcut.Adres = klinik.Adres;
        mevcut.Telefon = klinik.Telefon;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var klinik = await _db.Klinikler.FindAsync(id);
        if (klinik is null)
        {
            return IslemSonucu.Basarisiz("Klinik bulunamadı.");
        }

        // İş kuralı: randevu geçmişi olan klinik silinemez
        var randevusuVar = await _db.Randevular.AnyAsync(r => r.Hizmet.KlinikId == id);
        if (randevusuVar)
        {
            return IslemSonucu.Basarisiz("Bu kliniğe ait randevular olduğu için silinemez.");
        }

        _db.Klinikler.Remove(klinik); // Hizmetler, veterinerler ve çalışma saatleri de silinir (cascade)
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<bool> CalismaSaatleriniGuncelleAsync(int klinikId, IEnumerable<CalismaSaati> saatler)
    {
        var klinik = await _db.Klinikler
            .Include(k => k.CalismaSaatleri)
            .FirstOrDefaultAsync(k => k.Id == klinikId);

        if (klinik is null)
        {
            return false;
        }

        foreach (var yeni in saatler)
        {
            var mevcut = klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == yeni.Gun);
            if (mevcut is null)
            {
                klinik.CalismaSaatleri.Add(new CalismaSaati
                {
                    Gun = yeni.Gun,
                    Acilis = yeni.Acilis,
                    Kapanis = yeni.Kapanis,
                    KapaliMi = yeni.KapaliMi
                });
            }
            else
            {
                mevcut.Acilis = yeni.Acilis;
                mevcut.Kapanis = yeni.Kapanis;
                mevcut.KapaliMi = yeni.KapaliMi;
            }
        }

        await _db.SaveChangesAsync();
        return true;
    }
}