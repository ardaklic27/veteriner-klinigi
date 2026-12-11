using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public class UzmanlikService : IUzmanlikService
{
    private readonly ApplicationDbContext _db;

    public UzmanlikService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Uzmanlik>> TumunuGetirAsync()
    {
        return await _db.Uzmanliklar
            .Include(u => u.Veterinerler)
            .AsNoTracking()
            .OrderBy(u => u.Ad)
            .ToListAsync();
    }

    public async Task<Uzmanlik?> GetirAsync(int id)
    {
        return await _db.Uzmanliklar
            .Include(u => u.Veterinerler)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(Uzmanlik uzmanlik)
    {
        if (await AyniIsimVarMiAsync(uzmanlik))
        {
            return IslemSonucu.Basarisiz("Bu isimde bir uzmanlık alanı zaten var.");
        }

        _db.Uzmanliklar.Add(uzmanlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(Uzmanlik uzmanlik)
    {
        var mevcut = await _db.Uzmanliklar.FindAsync(uzmanlik.Id);
        if (mevcut is null)
        {
            return IslemSonucu.Basarisiz("Uzmanlık bulunamadı.");
        }

        if (await AyniIsimVarMiAsync(uzmanlik))
        {
            return IslemSonucu.Basarisiz("Bu isimde bir uzmanlık alanı zaten var.");
        }

        mevcut.Ad = uzmanlik.Ad;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var uzmanlik = await _db.Uzmanliklar.FindAsync(id);
        if (uzmanlik is null)
        {
            return IslemSonucu.Basarisiz("Uzmanlık bulunamadı.");
        }

        // İş kuralı: bir hekime atanmış uzmanlık silinemez, önce hekimden kaldırılmalı
        var hekimSayisi = await _db.Veterinerler.CountAsync(v => v.Uzmanliklar.Any(u => u.Id == id));
        if (hekimSayisi > 0)
        {
            return IslemSonucu.Basarisiz($"Bu uzmanlık {hekimSayisi} veterinere atanmış. Önce veterinerlerden kaldırın.");
        }

        _db.Uzmanliklar.Remove(uzmanlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private async Task<bool> AyniIsimVarMiAsync(Uzmanlik uzmanlik)
    {
        // SQLite büyük/küçük harfi ayrı sayar ("Cerrahi" ≠ "cerrahi") ve Türkçe İ/ı bilmez.
        // Bu yüzden diğer isimleri çekip karşılaştırmayı C# tarafında Türkçe kurala göre yapıyoruz.
        var digerIsimler = await _db.Uzmanliklar
            .Where(u => u.Id != uzmanlik.Id)
            .Select(u => u.Ad)
            .ToListAsync();

        return digerIsimler.Any(ad => Bicim.AyniMetin(ad, uzmanlik.Ad));
    }
}