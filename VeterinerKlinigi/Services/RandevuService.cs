using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Services;

public class RandevuService : IRandevuService
{
    // Uygun saatler 15 dakikalık adımlarla önerilir: 09:00, 09:15, 09:30 ...
    public const int SlotAraligiDakika = 15;

    // En fazla kaç gün sonrasına randevu alınabilir
    public const int EnFazlaGunIleri = 60;

    private readonly ApplicationDbContext _db;

    public RandevuService(ApplicationDbContext db)
    {
        _db = db;
    }

    // KİM HANGİ RANDEVUYU GÖREBİLİR? (6. gündeki ErisilebilirHayvanlar ile aynı fikir)
    // Admin: hepsi. Veteriner: yalnızca kendisine alınanlar. Üye: yalnızca kendi hayvanlarının randevuları.
    private IQueryable<Randevu> ErisilebilirRandevular(ClaimsPrincipal kullanici)
    {
        var sorgu = _db.Randevular.AsQueryable();

        if (kullanici.IsInRole(Roller.Admin))
        {
            return sorgu;
        }

        var kullaniciId = kullanici.KullaniciId();

        if (kullanici.IsInRole(Roller.Veteriner))
        {
            return sorgu.Where(r => r.Veteriner.KullaniciId == kullaniciId);
        }

        return sorgu.Where(r => r.EvcilHayvan.SahipId == kullaniciId);
    }

    public async Task<List<Randevu>> ListeleAsync(ClaimsPrincipal kullanici, RandevuDurumu? durum = null, int? evcilHayvanId = null)
    {
        var sorgu = ErisilebilirRandevular(kullanici)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsNoTracking();

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }

        if (evcilHayvanId.HasValue)
        {
            sorgu = sorgu.Where(r => r.EvcilHayvanId == evcilHayvanId.Value);
        }

        return await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public async Task<Randevu?> GetirAsync(int id, ClaimsPrincipal kullanici)
    {
        return await ErisilebilirRandevular(kullanici)
            .Include(r => r.EvcilHayvan).ThenInclude(h => h.Sahip)
            .Include(r => r.Veteriner).ThenInclude(v => v.Klinik)
            .Include(r => r.Hizmet)
            .Include(r => r.MuayeneNotu)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<Veteriner>> HizmetiVerenVeterinerlerAsync(int hizmetId)
    {
        // Çoka çok ilişkide filtre: verdiği hizmetler arasında bu hizmet olan hekimler
        var veterinerler = await _db.Veterinerler
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .AsNoTracking()
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        foreach (var veteriner in veterinerler)
        {
            veteriner.Musaitlikler = veteriner.Musaitlikler
                .OrderBy(m => Bicim.HaftaSirasi(m.Gun))
                .ThenBy(m => m.Baslangic)
                .ToList();
        }

        return veterinerler;
    }

    // ÇAKIŞMA KONTROLÜNÜN KALBİ: bir hekimin bir günde bu hizmet için boş olan başlangıç saatleri.
    // Ekranda gösterilen saatler de, randevu kaydedilirken yapılan kontrol de bu metottan gelir.
    public async Task<List<TimeOnly>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih)
    {
        var bos = new List<TimeOnly>();

        var veteriner = await _db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Klinik).ThenInclude(k => k.CalismaSaatleri)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinerId);

        // Kural 1: hekim bu hizmeti veriyor olmalı
        var hizmet = veteriner?.Hizmetler.FirstOrDefault(h => h.Id == hizmetId);
        if (veteriner is null || hizmet is null)
        {
            return bos;
        }

        // Kural 2: geçmiş bir gün veya 60 günden sonrası olamaz
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun || tarih > bugun.AddDays(EnFazlaGunIleri))
        {
            return bos;
        }

        // Kural 3: klinik o gün açık olmalı
        var calisma = veteriner.Klinik.CalismaSaatleri.FirstOrDefault(c => c.Gun == tarih.DayOfWeek);
        if (calisma is null || calisma.KapaliMi)
        {
            return bos;
        }

        // Hekimin o günkü dolu aralıkları. Reddedilen ve iptal edilen randevular saati boşaltır.
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var doluAraliklar = await _db.Randevular
            .Where(r => r.VeterinerId == veterinerId
                     && r.BaslangicZamani >= gunBasi
                     && r.BaslangicZamani < gunSonu
                     && (r.Durum == RandevuDurumu.Bekliyor
                         || r.Durum == RandevuDurumu.Onaylandi
                         || r.Durum == RandevuDurumu.Tamamlandi))
            .Select(r => new { r.BaslangicZamani, r.SureDakika })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sure = hizmet.SureDakika;

        foreach (var (basDk, bitDk) in CalismaAraliklari(veteriner.Musaitlikler, calisma, tarih.DayOfWeek))
        {
            // Kural 4: hizmet, müsaitlik bitmeden tamamlanmalı (müsaitlik 17:00'de bitiyorsa 30 dk'lık muayene en geç 16:30'da başlar)
            for (var dk = basDk; dk + sure <= bitDk; dk += SlotAraligiDakika)
            {
                var aday = gunBasi.AddMinutes(dk);
                var adayBitis = aday.AddMinutes(sure);

                // Kural 5: geçmiş saat olamaz (bugün 14:20 ise 14:15 önerilmez)
                if (aday <= simdi)
                {
                    continue;
                }

                // Kural 6: ÇAKIŞMA. İki aralık, biri diğeri bitmeden başlıyorsa çakışır (5. gündeki müsaitlik kontrolüyle aynı formül).
                var cakisiyor = doluAraliklar.Any(d =>
                    aday < d.BaslangicZamani.AddMinutes(d.SureDakika) &&
                    d.BaslangicZamani < adayBitis);

                if (!cakisiyor)
                {
                    bos.Add(TimeOnly.FromDateTime(aday));
                }
            }
        }

        return bos.Distinct().Order().ToList();
    }

    // Hekimin o günkü müsaitliklerini, kliniğin açık olduğu saatlerle kesiştirip dakika cinsinden aralıklara çevirir.
    // Bitişik aralıklar birleştirilir: 09:00–12:00 ve 12:00–17:00 → 09:00–17:00.
    // Birleştirmeseydik 30 dk'lık muayene 11:45'te başlayamazdı (12:15'te biter, ilk aralığa sığmaz).
    private static List<(int BasDk, int BitDk)> CalismaAraliklari(
        IEnumerable<VeterinerMusaitlik> musaitlikler, CalismaSaati calisma, DayOfWeek gun)
    {
        // Dakika cinsinden çalışıyoruz: 09:00 → 540. (TimeOnly gece yarısını geçince başa sarar, int sarmaz.)
        static int Dakika(TimeOnly saat) => (int)saat.ToTimeSpan().TotalMinutes;

        var araliklar = musaitlikler
            .Where(m => m.Gun == gun)
            .Select(m => (
                BasDk: Math.Max(Dakika(m.Baslangic), Dakika(calisma.Acilis)),
                BitDk: Math.Min(Dakika(m.Bitis), Dakika(calisma.Kapanis))))
            .Where(a => a.BasDk < a.BitDk)
            .OrderBy(a => a.BasDk)
            .ToList();

        var birlesik = new List<(int BasDk, int BitDk)>();
        foreach (var aralik in araliklar)
        {
            if (birlesik.Count > 0 && aralik.BasDk <= birlesik[^1].BitDk)
            {
                // Öncekiyle bitişik: sonunu uzat
                birlesik[^1] = (birlesik[^1].BasDk, Math.Max(birlesik[^1].BitDk, aralik.BitDk));
            }
            else
            {
                birlesik.Add(aralik);
            }
        }

        return birlesik;
    }

        // 9. gün: TARİHE GÖRE UYGUN HEKİMLER. 8. günde bu döngü API controller'ındaydı; MCP de kullanacağı için servise taşındı.
    // veterinerId verilirse yalnızca o hekime bakılır.
    public async Task<List<UygunVeterinerDto>> UygunVeterinerleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var sonuc = new List<UygunVeterinerDto>();

        foreach (var veteriner in await HizmetiVerenVeterinerlerAsync(hizmetId))
        {
            if (veterinerId.HasValue && veteriner.Id != veterinerId.Value)
            {
                continue;
            }

            // Çakışma, çalışma saati, müsaitlik ve geçmiş saat kuralları yine tek yerde: UygunSaatleriGetirAsync
            var saatler = await UygunSaatleriGetirAsync(veteriner.Id, hizmetId, tarih);
            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto(veteriner.Id, veteriner.AdSoyad, saatler.Count, saatler.Select(Bicim.Saat).ToList()));
            }
        }

        // En çok boş saati olan hekim en üstte
        return sonuc.OrderByDescending(v => v.BosSaatSayisi).ThenBy(v => v.AdSoyad).ToList();
    }
    
    public async Task<IslemSonucu> OlusturAsync(Randevu randevu, ClaimsPrincipal kullanici)
    {
        // Hayvan, giriş yapan üyenin olmalı. Başkasının hayvanının id'si yazılırsa bulunamaz.
        var kullaniciId = kullanici.KullaniciId();
        var hayvan = await _db.EvcilHayvanlar
            .FirstOrDefaultAsync(h => h.Id == randevu.EvcilHayvanId && h.SahipId == kullaniciId);

        if (hayvan is null)
        {
            return IslemSonucu.Bulunamadi("Evcil hayvan bulunamadı.");
        }

        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == randevu.HizmetId);
        if (hizmet is null)
        {
            return IslemSonucu.Bulunamadi("Hizmet bulunamadı.");
        }

        var hekimBuHizmetiVeriyor = await _db.Veterinerler
            .AnyAsync(v => v.Id == randevu.VeterinerId && v.Hizmetler.Any(h => h.Id == hizmet.Id));

        if (!hekimBuHizmetiVeriyor)
        {
            return IslemSonucu.Basarisiz("Seçilen veteriner bu hizmeti vermiyor.");
        }

        // İşlem (transaction): kontrol ile kayıt arasında başka bir istek araya giremez.
        // SQLite'ta bu, veritabanını yazma için kilitler; aynı anda gelen ikinci istek bizim bitirmemizi bekler.
        await using var islem = await _db.Database.BeginTransactionAsync();

        // Sunucu, tarayıcıdan gelen saate güvenmez: uygun saatleri yeniden hesaplar ve seçilen saat listede mi bakar.
        // Böylece çalışma saati, müsaitlik, geçmiş saat ve hekim çakışması kuralları tek satırda kontrol edilir.
        var tarih = DateOnly.FromDateTime(randevu.BaslangicZamani);
        var saat = TimeOnly.FromDateTime(randevu.BaslangicZamani);
        var uygunSaatler = await UygunSaatleriGetirAsync(randevu.VeterinerId, hizmet.Id, tarih);

        if (!uygunSaatler.Contains(saat))
        {
            return IslemSonucu.Cakisma(
                $"{Bicim.Tarih(tarih)} {Bicim.Saat(saat)} artık uygun değil. Başka bir randevu alınmış olabilir, lütfen listeden yeni bir saat seçin.");
        }

        // Aynı hayvan aynı saatte iki ayrı hekimde olamaz
        var bitis = randevu.BaslangicZamani.AddMinutes(hizmet.SureDakika);
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var hayvaninGunlukRandevulari = await _db.Randevular
            .Where(r => r.EvcilHayvanId == hayvan.Id
                     && r.BaslangicZamani >= gunBasi
                     && r.BaslangicZamani < gunBasi.AddDays(1)
                     && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .ToListAsync();

        if (hayvaninGunlukRandevulari.Any(r => randevu.BaslangicZamani < r.BitisZamani && r.BaslangicZamani < bitis))
        {
            return IslemSonucu.Cakisma($"{hayvan.Ad} için bu saatlerde başka bir randevu var.");
        }

        // Süre ve ücret hizmetten KOPYALANIR. Admin yarın fiyatı değiştirse bile bu randevunun ücreti değişmez.
        var yeni = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            VeterinerId = randevu.VeterinerId,
            HizmetId = hizmet.Id,
            BaslangicZamani = randevu.BaslangicZamani,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor,
            SahipNotu = randevu.SahipNotu,
            OlusturmaTarihi = DateTime.Now
        };

        _db.Randevular.Add(yeni);
        await _db.SaveChangesAsync();
        await islem.CommitAsync();

        randevu.Id = yeni.Id; // Controller, yeni randevunun detay sayfasına yönlendirebilsin
        return IslemSonucu.Tamam();
    }

    // ---------- Durum akışı ----------
    // Bekliyor ──Onayla──▶ Onaylandı ──Muayene notu──▶ Tamamlandı
    //    │                    │
    //    ├──Reddet──▶ Reddedildi
    //    └──İptal (üye)───────┴──▶ İptal edildi

    public async Task<IslemSonucu> OnaylaAsync(int id, ClaimsPrincipal kullanici)
    {
        var randevu = await ErisilebilirRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
        {
            return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        if (!kullanici.PersonelMi())
        {
            return IslemSonucu.Yasak("Randevuyu yalnızca veteriner veya admin onaylayabilir.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu.Cakisma("Yalnızca bekleyen randevular onaylanabilir.");
        }

        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return IslemSonucu.Cakisma("Saati geçmiş bir randevu onaylanamaz.");
        }

        randevu.Durum = RandevuDurumu.Onaylandi;
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> ReddetAsync(int id, ClaimsPrincipal kullanici)
    {
        var randevu = await ErisilebilirRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
        {
            return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        if (!kullanici.PersonelMi())
        {
            return IslemSonucu.Yasak("Randevuyu yalnızca veteriner veya admin reddedebilir.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu.Cakisma("Yalnızca bekleyen randevular reddedilebilir.");
        }

        randevu.Durum = RandevuDurumu.Reddedildi; // Saat boşalır, başka biri alabilir
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> IptalEtAsync(int id, ClaimsPrincipal kullanici)
    {
        var randevu = await ErisilebilirRandevular(kullanici).FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
        {
            return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        if (kullanici.PersonelMi())
        {
            return IslemSonucu.Yasak("Randevuyu yalnızca hayvan sahibi iptal edebilir. Personel bekleyen randevuyu reddedebilir.");
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor && randevu.Durum != RandevuDurumu.Onaylandi)
        {
            return IslemSonucu.Cakisma("Yalnızca bekleyen veya onaylanmış randevular iptal edilebilir.");
        }

        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return IslemSonucu.Cakisma("Saati geçmiş bir randevu iptal edilemez.");
        }

        randevu.Durum = RandevuDurumu.IptalEdildi; // Saat boşalır, başka biri alabilir
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // Kalıcı silme yalnızca Admin'e açık (yanlış girilmiş / test kaydını temizlemek için).
    // Üye iptal eder, veteriner reddeder; onlarda kayıt geçmiş olarak kalır.
    public async Task<IslemSonucu> SilAsync(int id, ClaimsPrincipal kullanici)
    {
        if (!kullanici.IsInRole(Roller.Admin))
        {
            return IslemSonucu.Yasak("Randevuyu yalnızca Admin silebilir.");
        }

        var randevu = await _db.Randevular.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu is null)
        {
            return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        _db.Randevular.Remove(randevu); // Varsa muayene notu da birlikte silinir (cascade)
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    public async Task<IslemSonucu> MuayeneNotuKaydetAsync(MuayeneNotu not, ClaimsPrincipal kullanici)
    {
        if (!kullanici.PersonelMi())
        {
            return IslemSonucu.Yasak("Muayene notunu yalnızca veteriner veya admin yazabilir.");
        }

        var randevu = await ErisilebilirRandevular(kullanici)
            .Include(r => r.MuayeneNotu)
            .FirstOrDefaultAsync(r => r.Id == not.RandevuId);

        if (randevu is null)
        {
            return IslemSonucu.Bulunamadi("Randevu bulunamadı.");
        }

        if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            return IslemSonucu.Cakisma("Muayene notu yalnızca onaylanmış randevulara yazılabilir.");
        }

        if (DateOnly.FromDateTime(randevu.BaslangicZamani) > DateOnly.FromDateTime(DateTime.Today))
        {
            return IslemSonucu.Cakisma("Muayene notu randevu günü geldiğinde yazılabilir.");
        }

        if (randevu.MuayeneNotu is null)
        {
            randevu.MuayeneNotu = new MuayeneNotu { OlusturmaTarihi = DateTime.Now };
        }

        // Yalnızca bu üç alan kopyalanır; RandevuId formdan değil, bulunan randevudan gelir
        randevu.MuayeneNotu.Teshis = not.Teshis;
        randevu.MuayeneNotu.Tedavi = not.Tedavi;
        randevu.MuayeneNotu.Notlar = not.Notlar;

        randevu.Durum = RandevuDurumu.Tamamlandi; // Muayene yapıldı
        await _db.SaveChangesAsync();
        return IslemSonucu.Tamam();
    }

    // ---------- 8. gün: Hizmet bazlı ciro raporu ----------
    // Yalnızca TAMAMLANAN randevular ciroya girer (bekleyen, reddedilen, iptal edilen para getirmez).
    // Ücret randevuya kopyalandığı için (7. gün) hizmetin fiyatı sonradan değişse de rapor doğru kalır.
    public async Task<CiroRaporuDto> HizmetBazliCiroAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = _db.Randevular
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic.HasValue)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= bas);
        }

        if (bitis.HasValue)
        {
            // Bitiş günü dahil: 31.12 ise 01.01 00:00'dan önceki her şey
            var bit = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < bit);
        }

        // GROUP BY: aynı hizmetin randevuları bir grupta toplanır, her grup için sayı / toplam / ortalama hesaplanır.
        // Bu sorgunun tamamı SQL'de çalışır (2. günde decimal'i double sakladığımız için SQLite SUM yapabiliyor).
        var satirlar = await sorgu
            .GroupBy(r => new { r.HizmetId, r.Hizmet.Ad })
            .Select(g => new HizmetCiroDto(
                g.Key.HizmetId,
                g.Key.Ad,
                g.Count(),
                g.Sum(r => r.Ucret),
                g.Average(r => r.Ucret)))
            .ToListAsync();

        // En çok kazandıran hizmet en üstte. Ortalama kuruşa yuvarlanır.
        satirlar = satirlar
            .OrderByDescending(s => s.ToplamCiro)
            .Select(s => s with { OrtalamaUcret = Math.Round(s.OrtalamaUcret, 2) })
            .ToList();

        return new CiroRaporuDto(
            baslangic,
            bitis,
            satirlar.Sum(s => s.RandevuSayisi),
            satirlar.Sum(s => s.ToplamCiro),
            satirlar);
    }
}
