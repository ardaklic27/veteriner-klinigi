using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.Enums;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

// Giriş yapan herkes girer; kimin hangi randevuyu göreceğine servis karar verir.
[Authorize]
public class RandevularController : Controller
{
    private const string PersonelRolleri = Roller.Admin + "," + Roller.Veteriner; // "Admin,Veteriner" = ikisinden biri

    private readonly IRandevuService _randevuService;
    private readonly IEvcilHayvanService _hayvanService;
    private readonly IHizmetService _hizmetService;

    public RandevularController(IRandevuService randevuService, IEvcilHayvanService hayvanService, IHizmetService hizmetService)
    {
        _randevuService = randevuService;
        _hayvanService = hayvanService;
        _hizmetService = hizmetService;
    }

    // /Randevular?durum=Bekliyor&hayvanId=3
    public async Task<IActionResult> Index(RandevuDurumu? durum, int? hayvanId)
    {
        ViewBag.Durumlar = new SelectList(
            Enum.GetValues<RandevuDurumu>().Select(d => new { Deger = d, Ad = RandevuGorunum.Metin(d) }),
            "Deger", "Ad", durum);
        ViewBag.HayvanId = hayvanId;

        return View(await _randevuService.ListeleAsync(User, durum, hayvanId));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await _randevuService.GetirAsync(id, User);

        // Başkasının randevusuysa "yok" deriz (404), 6. gündeki gibi
        return randevu is null ? NotFound() : View(randevu);
    }

    // Randevu formu adım adım dolar: hayvan + hizmet → veteriner → tarih → uygun saatler.
    // Her seçimde form GET ile aynı sayfaya gönderilir, seçimler adres çubuğunda kalır.
    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Al(RandevuAlViewModel model)
    {
        // GET'te henüz her şey seçilmemiş olabilir; "Hizmet seçin" gibi uyarılar şimdiden çıkmasın
        ModelState.Clear();
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    [HttpPost]
    [ActionName("Al")]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlOnay(RandevuAlViewModel model)
    {
        if (ModelState.IsValid)
        {
            var randevu = new Randevu
            {
                EvcilHayvanId = model.EvcilHayvanId!.Value,
                HizmetId = model.HizmetId!.Value,
                VeterinerId = model.VeterinerId!.Value,
                BaslangicZamani = model.Tarih!.Value.ToDateTime(model.Saat!.Value), // tarih + saat birleşir
                SahipNotu = string.IsNullOrWhiteSpace(model.SahipNotu) ? null : model.SahipNotu.Trim()
            };

            var sonuc = await _randevuService.OlusturAsync(randevu, User);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebiniz alındı. Veteriner onayladığında durumu \"Onaylandı\" olacak.";
                return RedirectToAction(nameof(Detay), new { id = randevu.Id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        model.Saat = null; // Saat artık uygun olmayabilir, listeden yeniden seçilsin
        await SecenekleriDoldurAsync(model);
        return View("Al", model);
    }

    [HttpPost]
    [Authorize(Roles = PersonelRolleri)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var sonuc = await _randevuService.OnaylaAsync(id, User);
        return DetayaDon(id, sonuc, "Randevu onaylandı.");
    }

    [HttpPost]
    [Authorize(Roles = PersonelRolleri)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var sonuc = await _randevuService.ReddetAsync(id, User);
        return DetayaDon(id, sonuc, "Randevu reddedildi.");
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalEt(int id)
    {
        var sonuc = await _randevuService.IptalEtAsync(id, User);
        return DetayaDon(id, sonuc, "Randevu iptal edildi.");
    }

    [HttpPost]
    [Authorize(Roles = Roller.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var sonuc = await _randevuService.SilAsync(id, User);
        if (!sonuc.Basarili)
        {
            TempData["Hata"] = sonuc.Hata;
            return RedirectToAction(nameof(Detay), new { id });
        }

        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = PersonelRolleri)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotu([FromRoute] int id, MuayeneNotuFormViewModel model)
    {
        // [FromRoute]: randevu id'si adres çubuğundan okunur, formdaki RandevuId ile aynı olmalı (6. gündeki tuzak)
        if (id != model.RandevuId)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(Detay), new { id });
        }

        var sonuc = await _randevuService.MuayeneNotuKaydetAsync(new MuayeneNotu
        {
            RandevuId = id,
            Teshis = model.Teshis.Trim(),
            Tedavi = string.IsNullOrWhiteSpace(model.Tedavi) ? null : model.Tedavi.Trim(),
            Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim()
        }, User);

        return DetayaDon(id, sonuc, "Muayene notu kaydedildi, randevu tamamlandı.");
    }

    private IActionResult DetayaDon(int id, IslemSonucu sonuc, string basariMesaji)
    {
        if (sonuc.Basarili)
        {
            TempData["Basari"] = basariMesaji;
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Detay), new { id });
    }

    // Formdaki açılır listeler ve uygun saatler
    private async Task SecenekleriDoldurAsync(RandevuAlViewModel model)
    {
        var hayvanlar = await _hayvanService.ListeleAsync(User); // Üye için yalnızca kendi hayvanları
        ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", model.EvcilHayvanId);

        var hizmetler = await _hizmetService.TumunuGetirAsync();
        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} ({h.Klinik.Ad}) – {h.SureDakika} dk – {Bicim.Para(h.Ucret)}" }),
            "Id", "Ad", model.HizmetId);

        var veterinerler = new List<Veteriner>();
        if (model.HizmetId.HasValue)
        {
            veterinerler = await _randevuService.HizmetiVerenVeterinerlerAsync(model.HizmetId.Value);
        }

        // Hizmet değiştiyse önceki hekim bu hizmeti vermiyor olabilir; seçim temizlenir
        if (!veterinerler.Any(v => v.Id == model.VeterinerId))
        {
            model.VeterinerId = null;
        }

        ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad", model.VeterinerId);
        ViewBag.SeciliVeteriner = veterinerler.FirstOrDefault(v => v.Id == model.VeterinerId);

        // Üç seçim de yapıldıysa uygun saatler hesaplanır
        if (model.HizmetId.HasValue && model.VeterinerId.HasValue && model.Tarih.HasValue)
        {
            ViewBag.UygunSaatler = await _randevuService.UygunSaatleriGetirAsync(
                model.VeterinerId.Value, model.HizmetId.Value, model.Tarih.Value);
        }
    }
}