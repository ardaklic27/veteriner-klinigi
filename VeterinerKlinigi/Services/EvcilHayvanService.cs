using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public class EvcilHayvanService : IEvcilHayvanService
{
    private readonly ApplicationDbContext _db;
    private readonly IFotografService _fotografService;

    public EvcilHayvanService(ApplicationDbContext db, IFotografService fotografService)
    {
        _db = db;
        _fotografService = fotografService;
    }

    // SAHİPLİK KONTROLÜNÜN KALBİ: bütün sorgular buradan başlar.
    // Üye ise sorguya "SahipId = benim Id'm" şartı eklenir; personel (Admin/Veteriner) hepsini görür.
    // Böylece adres çubuğunda id değiştirilse bile başkasının hayvanı hiçbir metotta bulunamaz.
    private IQueryable<EvcilHayvan> ErisilebilirHayvanlar(ClaimsPrincipal kullanici)
    {
        var sorgu = _db.EvcilHayvanlar.AsQueryable();

        if (!kullanici.PersonelMi())
        {
            var kullaniciId = kullanici.KullaniciId();
            sorgu = sorgu.Where(h => h.SahipId == kullaniciId);
        }

        return sorgu;
    }

    public async Task<List<EvcilHayvan>> ListeleAsync(ClaimsPrincipal kullanici, string? arama = null, string? tur = null)
    {
        var sorgu = ErisilebilirHayvanlar(kullanici)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .AsSplitQuery()
            .AsNoTracking();

        if (!string.IsNullOrEmpty(tur))
        {
            sorgu = sorgu.Where(h => h.Tur == tur); // SQL'de WHERE olarak çalışır
        }

        var hayvanlar = await sorgu
            .OrderBy(h => h.Ad)
            .ToListAsync();

        // Arama C# tarafında: SQLite "Çakıl" ile "çakıl"ı farklı sayar, Türkçe kurala göre biz karşılaştırıyoruz.
        if (!string.IsNullOrWhiteSpace(arama))
        {
            hayvanlar = hayvanlar
                .Where(h => Bicim.Iceriyor(h.Ad, arama)
                         || Bicim.Iceriyor(h.Sahip.AdSoyad, arama)
                         || Bicim.Iceriyor(h.Sahip.Email, arama))
                .ToList();
        }

        return hayvanlar;
    }

    public async Task<EvcilHayvan?> GetirAsync(int id, ClaimsPrincipal kullanici)
    {
        var hayvan = await ErisilebilirHayvanlar(kullanici)
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hayvan is not null)
        {
            // En son yapılan aşı en üstte
            hayvan.AsiKayitlari = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .ThenByDescending(a => a.Id)
                .ToList();
        }

        return hayvan;
    }

    public async Task<IslemSonucu> EkleAsync(EvcilHayvan hayvan, IFormFile? fotograf, ClaimsPrincipal kullanici)
    {
        var kontrol = HayvanKurallariniKontrolEt(hayvan);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        // Sahip formdan ALINMAZ, her zaman giriş yapan kullanıcıdır.
        // Biri formun içine SahipId ekleyip gönderse bile burada ezilir.
        hayvan.SahipId = kullanici.KullaniciId();

        if (fotograf is not null)
        {
            var (yol, hata) = await _fotografService.KaydetAsync(fotograf);
            if (hata is not null)
            {
                return IslemSonucu.Basarisiz(hata);
            }
            hayvan.FotografYolu = yol;
        }

        _db.EvcilHayvanlar.Add(hayvan);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> GuncelleAsync(EvcilHayvan hayvan, IFormFile? fotograf, bool fotografiKaldir, ClaimsPrincipal kullanici)
    {
        var mevcut = await ErisilebilirHayvanlar(kullanici).FirstOrDefaultAsync(h => h.Id == hayvan.Id);
        if (mevcut is null)
        {
            return IslemSonucu.Basarisiz("Evcil hayvan bulunamadı.");
        }

        var kontrol = HayvanKurallariniKontrolEt(hayvan);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        var silinecekFotograf = (string?)null;

        if (fotograf is not null)
        {
            var (yol, hata) = await _fotografService.KaydetAsync(fotograf);
            if (hata is not null)
            {
                return IslemSonucu.Basarisiz(hata);
            }
            silinecekFotograf = mevcut.FotografYolu; // Eski fotoğraf, kayıt başarılı olunca silinecek
            mevcut.FotografYolu = yol;
        }
        else if (fotografiKaldir)
        {
            silinecekFotograf = mevcut.FotografYolu;
            mevcut.FotografYolu = null;
        }

        // Yalnızca formdaki alanlar kopyalanır. SahipId'ye dokunulmaz: hayvan başkasına devredilemez.
        mevcut.Ad = hayvan.Ad;
        mevcut.Tur = hayvan.Tur;
        mevcut.Irk = hayvan.Irk;
        mevcut.DogumTarihi = hayvan.DogumTarihi;
        mevcut.Kilo = hayvan.Kilo;

        await _db.SaveChangesAsync();
        _fotografService.Sil(silinecekFotograf);
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> SilAsync(int id, ClaimsPrincipal kullanici)
    {
        var hayvan = await ErisilebilirHayvanlar(kullanici).FirstOrDefaultAsync(h => h.Id == id);
        if (hayvan is null)
        {
            return IslemSonucu.Basarisiz("Evcil hayvan bulunamadı.");
        }

        // İş kuralı: randevu geçmişi olan hayvan silinemez (muayene kayıtları kaybolmasın)
        if (await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            return IslemSonucu.Basarisiz($"{hayvan.Ad} adına randevu kayıtları olduğu için silinemez.");
        }

        var fotograf = hayvan.FotografYolu;
        _db.EvcilHayvanlar.Remove(hayvan); // Aşı kayıtları da otomatik silinir (cascade)
        await _db.SaveChangesAsync();
        _fotografService.Sil(fotograf);
        return IslemSonucu.Tamam();
    }

    public async Task<AsiKaydi?> AsiGetirAsync(int hayvanId, int asiId, ClaimsPrincipal kullanici)
    {
        // Çift kontrol: 1) hayvan bu kullanıcıya ait mi, 2) aşı bu hayvana ait mi
        var hayvan = await ErisilebilirHayvanlar(kullanici)
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hayvanId);

        if (hayvan is null)
        {
            return null;
        }

        var asi = await _db.AsiKayitlari
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvanId == hayvanId);

        if (asi is not null)
        {
            asi.EvcilHayvan = hayvan; // Sayfada hayvanın adını göstermek için
        }

        return asi;
    }

    public async Task<IslemSonucu> AsiEkleAsync(AsiKaydi asi, ClaimsPrincipal kullanici)
    {
        var hayvan = await ErisilebilirHayvanlar(kullanici).FirstOrDefaultAsync(h => h.Id == asi.EvcilHayvanId);
        if (hayvan is null)
        {
            return IslemSonucu.Basarisiz("Evcil hayvan bulunamadı.");
        }

        var kontrol = AsiKurallariniKontrolEt(asi, hayvan);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        _db.AsiKayitlari.Add(new AsiKaydi
        {
            EvcilHayvanId = hayvan.Id,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi
        });

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> AsiGuncelleAsync(AsiKaydi asi, ClaimsPrincipal kullanici)
    {
        var hayvan = await ErisilebilirHayvanlar(kullanici).FirstOrDefaultAsync(h => h.Id == asi.EvcilHayvanId);
        var mevcut = hayvan is null
            ? null
            : await _db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == asi.Id && a.EvcilHayvanId == hayvan.Id);

        if (hayvan is null || mevcut is null)
        {
            return IslemSonucu.Basarisiz("Aşı kaydı bulunamadı.");
        }

        var kontrol = AsiKurallariniKontrolEt(asi, hayvan);
        if (!kontrol.Basarili)
        {
            return kontrol;
        }

        mevcut.AsiAdi = asi.AsiAdi;
        mevcut.YapildigiTarih = asi.YapildigiTarih;
        mevcut.SonrakiDozTarihi = asi.SonrakiDozTarihi;

        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> AsiSilAsync(int hayvanId, int asiId, ClaimsPrincipal kullanici)
    {
        var hayvanErisilebilir = await ErisilebilirHayvanlar(kullanici).AnyAsync(h => h.Id == hayvanId);
        var asi = hayvanErisilebilir
            ? await _db.AsiKayitlari.FirstOrDefaultAsync(a => a.Id == asiId && a.EvcilHayvanId == hayvanId)
            : null;

        if (asi is null)
        {
            return IslemSonucu.Basarisiz("Aşı kaydı bulunamadı.");
        }

        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }
    // ---------- 8. gün: Aşı takvimi ----------
    // Sonraki dozu GECİKMİŞ ya da önümüzdeki "gunSayisi" gün içinde olan aşılar, tarihe göre sıralı.
    // Üye yalnızca kendi hayvanlarını, personel bütün hayvanları görür (yine ErisilebilirHayvanlar).
    public async Task<List<AsiTakvimiDto>> AsiTakvimiAsync(ClaimsPrincipal kullanici, int gunSayisi, int? evcilHayvanId = null)
    {
        var hayvanlar = ErisilebilirHayvanlar(kullanici);

        if (evcilHayvanId.HasValue)
        {
            hayvanlar = hayvanlar.Where(h => h.Id == evcilHayvanId.Value);
        }

        // SelectMany: "bu hayvanların bütün aşı kayıtları" (hayvan başına bir liste → tek düz liste)
        var kayitlar = await hayvanlar
            .SelectMany(h => h.AsiKayitlari)
            .Include(a => a.EvcilHayvan)
            .AsNoTracking()
            .ToListAsync();

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var sinir = bugun.AddDays(gunSayisi);

        // "Yenilendi" kontrolü aşı adlarını Türkçe kurala göre karşılaştırır (Bicim.AyniMetin),
        // SQLite bunu yapamadığı için bu kısım bellekte (C# LINQ) çalışır.
        return kayitlar
            .Where(a => a.SonrakiDozTarihi is not null && a.SonrakiDozTarihi.Value <= sinir) // gecikmiş olanlar da dahil
            .Where(a => !AsiTakvimi.Yenilendi(a, kayitlar))                                   // aynı aşı sonradan yapıldıysa gösterme
            .OrderBy(a => a.SonrakiDozTarihi)
            .ThenBy(a => a.EvcilHayvan.Ad)
            .Select(a =>
            {
                var kalanGun = a.SonrakiDozTarihi!.Value.DayNumber - bugun.DayNumber;
                return new AsiTakvimiDto(
                    a.EvcilHayvanId,
                    a.EvcilHayvan.Ad,
                    a.AsiAdi,
                    a.YapildigiTarih,
                    a.SonrakiDozTarihi.Value,
                    kalanGun,
                    kalanGun < 0,
                    AsiTakvimi.Durum(a, kayitlar, bugun).Metin);
            })
            .ToList();
    }
    private static IslemSonucu HayvanKurallariniKontrolEt(EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (!HayvanTurleri.Tumu.Contains(hayvan.Tur))
        {
            return IslemSonucu.Basarisiz("Lütfen listeden bir tür seçin.");
        }

        if (hayvan.DogumTarihi > bugun)
        {
            return IslemSonucu.Basarisiz("Doğum tarihi ileri bir tarih olamaz.");
        }

        if (hayvan.DogumTarihi < bugun.AddYears(-50))
        {
            return IslemSonucu.Basarisiz("Doğum tarihi 50 yıldan eski olamaz.");
        }

        return IslemSonucu.Tamam();
    }

    private static IslemSonucu AsiKurallariniKontrolEt(AsiKaydi asi, EvcilHayvan hayvan)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        if (asi.YapildigiTarih > bugun)
        {
            return IslemSonucu.Basarisiz("Aşı tarihi ileri bir tarih olamaz. Gelecekteki doz için \"Sonraki Doz\" alanını kullanın.");
        }

        if (asi.YapildigiTarih < hayvan.DogumTarihi)
        {
            return IslemSonucu.Basarisiz($"Aşı tarihi, {hayvan.Ad} adlı hayvanın doğum tarihinden ({Bicim.Tarih(hayvan.DogumTarihi)}) önce olamaz.");
        }

        if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi <= asi.YapildigiTarih)
        {
            return IslemSonucu.Basarisiz("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
        }

        return IslemSonucu.Tamam();
    }
}