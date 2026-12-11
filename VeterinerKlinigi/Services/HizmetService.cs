using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Helpers;

namespace VeterinerKlinigi.Services;

public class HizmetService : IHizmetService
{
    private readonly ApplicationDbContext _db;

    public HizmetService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Hizmet>> TumunuGetirAsync(int? klinikId = null)
    {
        // LINQ: sorgu adım adım kurulur, ToListAsync çağrılınca tek SQL olarak çalışır
        var sorgu = _db.Hizmetler
            .Include(h => h.Klinik)
            .AsNoTracking();

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(h => h.KlinikId == klinikId.Value);
        }

        return await sorgu
            .OrderBy(h => h.Klinik.Ad)
            .ThenBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<Hizmet?> GetirAsync(int id)
    {
        return await _db.Hizmetler
            .Include(h => h.Klinik)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(Hizmet hizmet)
    {
        var kontrol = await KurallariKontrolEtAsync(hizmet);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        _db.Hizmetler.Add(hizmet);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(Hizmet hizmet)
    {
        var mevcut = await _db.Hizmetler.FindAsync(hizmet.Id);
        if (mevcut is null)
        {
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");
        }

        var kontrol = await KurallariKontrolEtAsync(hizmet);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        mevcut.KlinikId = hizmet.KlinikId;
        mevcut.Ad = hizmet.Ad;
        mevcut.Aciklama = hizmet.Aciklama;
        mevcut.SureDakika = hizmet.SureDakika;
        mevcut.Ucret = hizmet.Ucret;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet is null)
        {
            return IslemSonucu.Basarisiz("Hizmet bulunamadı.");
        }

        // İş kuralı: randevusu olan hizmet silinemez (geçmiş kayıtlar ve ciro raporu bozulmasın)
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            return IslemSonucu.Basarisiz("Bu hizmete ait randevular olduğu için silinemez.");
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private async Task<IslemSonucu> KurallariKontrolEtAsync(Hizmet hizmet)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == hizmet.KlinikId))
        {
            return IslemSonucu.Basarisiz("Seçilen klinik bulunamadı.");
        }

        // Aynı klinikte aynı isimde iki hizmet olmasın ("Genel Muayene" ile "genel muayene" de aynı sayılır)
        var digerIsimler = await _db.Hizmetler
            .Where(h => h.KlinikId == hizmet.KlinikId && h.Id != hizmet.Id)
            .Select(h => h.Ad)
            .ToListAsync();

        var ayniIsimVar = digerIsimler.Any(ad => Bicim.AyniMetin(ad, hizmet.Ad));

        return ayniIsimVar
            ? IslemSonucu.Basarisiz("Bu klinikte aynı isimde bir hizmet zaten var.")
            : IslemSonucu.Tamam();
    }
    
    }