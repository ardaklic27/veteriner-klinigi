using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly IVeterinerService _veterinerService;
    private readonly IKlinikService _klinikService;
    private readonly IUzmanlikService _uzmanlikService;
    private readonly IHizmetService _hizmetService;

    public VeterinerlerController(
        IVeterinerService veterinerService,
        IKlinikService klinikService,
        IUzmanlikService uzmanlikService,
        IHizmetService hizmetService)
    {
        _veterinerService = veterinerService;
        _klinikService = klinikService;
        _uzmanlikService = uzmanlikService;
        _hizmetService = hizmetService;
    }

    // /Admin/Veterinerler?klinikId=1&uzmanlikId=2 → iki filtre birlikte çalışır
    public async Task<IActionResult> Index(int? klinikId, int? uzmanlikId)
    {
        var klinikler = await _klinikService.TumunuGetirAsync();
        var uzmanliklar = await _uzmanlikService.TumunuGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad), klinikId);
        ViewBag.Uzmanliklar = new SelectList(uzmanliklar, nameof(Uzmanlik.Id), nameof(Uzmanlik.Ad), uzmanlikId);

        return View(await _veterinerService.TumunuGetirAsync(klinikId, uzmanlikId));
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        var model = new VeterinerFormViewModel();
        await FormListeleriniDoldurAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _veterinerService.EkleAsync(
                EntityyeDonustur(model), model.SeciliUzmanlikIdleri, model.SeciliHizmetIdleri, model.Email, model.Sifre);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"\"{model.AdSoyad}\" eklendi. Şimdi müsaitlik saatlerini girin.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await FormListeleriniDoldurAsync(model);
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _veterinerService.GetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        var model = new VeterinerFormViewModel
        {
            Id = veteriner.Id,
            KlinikId = veteriner.KlinikId,
            AdSoyad = veteriner.AdSoyad,
            Telefon = veteriner.Telefon,
            SeciliUzmanlikIdleri = veteriner.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList(),
            MevcutHesapEmail = veteriner.Kullanici?.Email
        };

        await FormListeleriniDoldurAsync(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _veterinerService.GuncelleAsync(
                EntityyeDonustur(model), model.SeciliUzmanlikIdleri, model.SeciliHizmetIdleri, model.Email, model.Sifre);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Veteriner güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await FormListeleriniDoldurAsync(model);
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _veterinerService.GetirAsync(id);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    [HttpPost]
    [ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _veterinerService.SilAsync(id);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Veteriner silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Musaitlik(int id)
    {
        var veteriner = await _veterinerService.GetirAsync(id);
        if (veteriner is null)
        {
            return NotFound();
        }

        ViewBag.Gunler = Enum.GetValues<DayOfWeek>()
            .OrderBy(Bicim.HaftaSirasi)
            .Select(g => new SelectListItem(Bicim.GunAdi(g), ((int)g).ToString()))
            .ToList();

        return View(veteriner);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikEkleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
        }
        else
        {
            var sonuc = await _veterinerService.MusaitlikEkleAsync(new VeterinerMusaitlik
            {
                VeterinerId = model.VeterinerId,
                Gun = model.Gun,
                Baslangic = model.Baslangic,
                Bitis = model.Bitis
            });

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Müsaitlik eklendi.";
            }
            else
            {
                TempData["Hata"] = sonuc.Hata;
            }
        }

        return RedirectToAction(nameof(Musaitlik), new { id = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int musaitlikId)
    {
        var sonuc = await _veterinerService.MusaitlikSilAsync(id, musaitlikId);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Müsaitlik silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Musaitlik), new { id });
    }

    private async Task FormListeleriniDoldurAsync(VeterinerFormViewModel model)
    {
        var klinikler = await _klinikService.TumunuGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad), model.KlinikId);
        model.TumUzmanliklar = await _uzmanlikService.TumunuGetirAsync();
        model.TumHizmetler = await _hizmetService.TumunuGetirAsync();
    }

    private static Veteriner EntityyeDonustur(VeterinerFormViewModel model) => new()
    {
        Id = model.Id,
        KlinikId = model.KlinikId,
        AdSoyad = model.AdSoyad.Trim(),
        Telefon = model.Telefon
    };
}