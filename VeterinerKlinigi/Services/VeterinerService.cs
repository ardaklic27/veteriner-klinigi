using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public class VeterinerService : IVeterinerService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerService(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<List<Veteriner>> TumunuGetirAsync(int? klinikId = null, int? uzmanlikId = null, int? hizmetId = null)
    {
        var sorgu = _db.Veterinerler
            .Include(v => v.Klinik)
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsSplitQuery()
            .AsNoTracking();

        if (klinikId.HasValue)
        {
            sorgu = sorgu.Where(v => v.KlinikId == klinikId.Value);
        }

        if (uzmanlikId.HasValue)
        {
            // Çoka çok ilişkide filtre: uzmanlıkları arasında bu uzmanlık olan hekimler
            sorgu = sorgu.Where(v => v.Uzmanliklar.Any(u => u.Id == uzmanlikId.Value));
        }

        if (hizmetId.HasValue)
        {
            // 8. gün (API): bu hizmeti verebilen hekimler
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId.Value));
        }

        return await sorgu
            .OrderBy(v => v.Klinik.Ad)
            .ThenBy(v => v.AdSoyad)
            .ToListAsync();
    }

    public async Task<Veteriner?> GetirAsync(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Klinik).ThenInclude(k => k.CalismaSaatleri)
            .Include(v => v.Kullanici)
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is not null)
        {
            veteriner.Musaitlikler = veteriner.Musaitlikler
                .OrderBy(m => Bicim.HaftaSirasi(m.Gun))
                .ThenBy(m => m.Baslangic)
                .ToList();

            veteriner.Klinik.CalismaSaatleri = veteriner.Klinik.CalismaSaatleri
                .OrderBy(c => Bicim.HaftaSirasi(c.Gun))
                .ToList();
        }

        return veteriner;
    }

    public async Task<IslemSonucu> EkleAsync(Veteriner veteriner, List<int> uzmanlikIdleri, List<int> hizmetIdleri, string? email, string? sifre)
    {
        var kontrol = await KurallariKontrolEtAsync(veteriner, hizmetIdleri);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        // E-posta girildiyse hekime giriş hesabı açılır
        if (!string.IsNullOrWhiteSpace(email))
        {
            var (kullaniciId, hata) = await HesapOlusturAsync(veteriner, email, sifre);
            if (hata is not null)
            {
                return IslemSonucu.Basarisiz(hata);
            }
            veteriner.KullaniciId = kullaniciId;
        }

        veteriner.Uzmanliklar = await _db.Uzmanliklar.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync();
        veteriner.Hizmetler = await _db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync();

        _db.Veterinerler.Add(veteriner);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(Veteriner veteriner, List<int> uzmanlikIdleri, List<int> hizmetIdleri, string? email, string? sifre)
    {
        var mevcut = await _db.Veterinerler
            .Include(v => v.Uzmanliklar)
            .Include(v => v.Hizmetler)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == veteriner.Id);

        if (mevcut is null)
        {
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");
        }

        var kontrol = await KurallariKontrolEtAsync(veteriner, hizmetIdleri);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        // Hesabı yoksa ve e-posta girildiyse şimdi açılır
        if (mevcut.KullaniciId is null && !string.IsNullOrWhiteSpace(email))
        {
            var (kullaniciId, hata) = await HesapOlusturAsync(veteriner, email, sifre);
            if (hata is not null)
            {
                return IslemSonucu.Basarisiz(hata);
            }
            mevcut.KullaniciId = kullaniciId;
        }

        mevcut.KlinikId = veteriner.KlinikId;
        mevcut.AdSoyad = veteriner.AdSoyad;
        mevcut.Telefon = veteriner.Telefon;

        // Çoka çok: eski seçimler temizlenir, yenileri eklenir. EF ara tabloyu kendisi günceller.
        mevcut.Uzmanliklar.Clear();
        foreach (var uzmanlik in await _db.Uzmanliklar.Where(u => uzmanlikIdleri.Contains(u.Id)).ToListAsync())
        {
            mevcut.Uzmanliklar.Add(uzmanlik);
        }

        mevcut.Hizmetler.Clear();
        foreach (var hizmet in await _db.Hizmetler.Where(h => hizmetIdleri.Contains(h.Id)).ToListAsync())
        {
            mevcut.Hizmetler.Add(hizmet);
        }

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner is null)
        {
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");
        }

        // İş kuralı: randevu geçmişi olan hekim silinemez
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            return IslemSonucu.Basarisiz("Bu veterinerin randevu kayıtları olduğu için silinemez.");
        }

        // Giriş hesabı silinmez, yalnızca Veteriner rolü geri alınır
        if (veteriner.Kullanici is not null)
        {
            await _userManager.RemoveFromRoleAsync(veteriner.Kullanici, Roller.Veteriner);
        }

        _db.Veterinerler.Remove(veteriner); // Müsaitlikleri ve uzmanlık/hizmet bağlantıları da silinir
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikEkleAsync(VeterinerMusaitlik yeni)
    {
        var veteriner = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .Include(v => v.Klinik).ThenInclude(k => k.CalismaSaatleri)
            .AsSplitQuery()
            .FirstOrDefaultAsync(v => v.Id == yeni.VeterinerId);

        if (veteriner is null)
        {
            return IslemSonucu.Basarisiz("Veteriner bulunamadı.");
        }

        var gunAdi = Bicim.GunAdi(yeni.Gun);

        if (yeni.Bitis <= yeni.Baslangic)
        {
            return IslemSonucu.Basarisiz("Bitiş saati başlangıç saatinden sonra olmalıdır.");
        }

        // Kural 1: klinik o gün açık olmalı
        var calisma = veteriner.Klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == yeni.Gun);
        if (calisma is null || calisma.KapaliMi)
        {
            return IslemSonucu.Basarisiz($"Klinik {gunAdi} günü kapalı.");
        }

        // Kural 2: müsaitlik kliniğin çalışma saatleri içinde olmalı
        if (yeni.Baslangic < calisma.Acilis || yeni.Bitis > calisma.Kapanis)
        {
            return IslemSonucu.Basarisiz(
                $"Klinik {gunAdi} günü {Bicim.Saat(calisma.Acilis)}–{Bicim.Saat(calisma.Kapanis)} arası açık. Müsaitlik bu aralıkta olmalıdır.");
        }

        // Kural 3: aynı gündeki başka bir müsaitlikle çakışmamalı.
        // İki aralık, biri diğeri bitmeden başlıyorsa çakışır. (7. günde randevu çakışmasında da aynı mantık)
        var cakisan = veteriner.Musaitlikler.FirstOrDefault(m =>
            m.Gun == yeni.Gun &&
            yeni.Baslangic < m.Bitis &&
            m.Baslangic < yeni.Bitis);

        if (cakisan is not null)
        {
            return IslemSonucu.Basarisiz(
                $"{gunAdi} {Bicim.Saat(cakisan.Baslangic)}–{Bicim.Saat(cakisan.Bitis)} müsaitliğiyle çakışıyor.");
        }

        veteriner.Musaitlikler.Add(new VeterinerMusaitlik
        {
            Gun = yeni.Gun,
            Baslangic = yeni.Baslangic,
            Bitis = yeni.Bitis
        });

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MusaitlikSilAsync(int veterinerId, int musaitlikId)
    {
        // Hem id hem hekim kontrol edilir: başka hekimin kaydı adres değiştirilerek silinemez
        var musaitlik = await _db.VeterinerMusaitlikleri
            .FirstOrDefaultAsync(m => m.Id == musaitlikId && m.VeterinerId == veterinerId);

        if (musaitlik is null)
        {
            return IslemSonucu.Basarisiz("Müsaitlik kaydı bulunamadı.");
        }

        _db.VeterinerMusaitlikleri.Remove(musaitlik);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    private async Task<IslemSonucu> KurallariKontrolEtAsync(Veteriner veteriner, List<int> hizmetIdleri)
    {
        if (!await _db.Klinikler.AnyAsync(k => k.Id == veteriner.KlinikId))
        {
            return IslemSonucu.Basarisiz("Seçilen klinik bulunamadı.");
        }

        // İş kuralı: hekim yalnızca kendi kliniğinin hizmetlerini verebilir
        var baskaKlinikHizmetiVar = await _db.Hizmetler
            .AnyAsync(h => hizmetIdleri.Contains(h.Id) && h.KlinikId != veteriner.KlinikId);

        return baskaKlinikHizmetiVar
            ? IslemSonucu.Basarisiz("Veteriner yalnızca kendi kliniğinin hizmetlerini verebilir.")
            : IslemSonucu.Tamam();
    }

    private async Task<(string? KullaniciId, string? Hata)> HesapOlusturAsync(Veteriner veteriner, string email, string? sifre)
    {
        if (string.IsNullOrEmpty(sifre))
        {
            return (null, "Giriş hesabı için şifre zorunludur.");
        }

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return (null, "Bu e-posta ile kayıtlı bir hesap zaten var.");
        }

        var kullanici = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            AdSoyad = veteriner.AdSoyad,
            PhoneNumber = veteriner.Telefon
        };

        var sonuc = await _userManager.CreateAsync(kullanici, sifre);
        if (!sonuc.Succeeded)
        {
            return (null, string.Join(" ", sonuc.Errors.Select(e => e.Description).Distinct()));
        }

        await _userManager.AddToRoleAsync(kullanici, Roller.Veteriner);
        return (kullanici.Id, null);
    }
}