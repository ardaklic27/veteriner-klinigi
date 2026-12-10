using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly IHizmetService _hizmetService;
    private readonly IKlinikService _klinikService;

    public HizmetlerController(IHizmetService hizmetService, IKlinikService klinikService)
    {
        _hizmetService = hizmetService;
        _klinikService = klinikService;
    }

    // /Admin/Hizmetler?klinikId=1 → yalnızca o kliniğin hizmetleri
    public async Task<IActionResult> Index(int? klinikId)
    {
        await KlinikListesiniHazirlaAsync(klinikId);
        ViewBag.SeciliKlinikId = klinikId;
        return View(await _hizmetService.TumunuGetirAsync(klinikId));
    }

    [HttpGet]
    public async Task<IActionResult> Ekle()
    {
        await KlinikListesiniHazirlaAsync();
        return View("Form", new HizmetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(HizmetFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _hizmetService.EkleAsync(EntityyeDonustur(model));
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"\"{model.Ad}\" hizmeti eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await KlinikListesiniHazirlaAsync(model.KlinikId);
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        if (hizmet is null)
        {
            return NotFound();
        }

        await KlinikListesiniHazirlaAsync(hizmet.KlinikId);
        return View("Form", new HizmetFormViewModel
        {
            Id = hizmet.Id,
            KlinikId = hizmet.KlinikId,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, HizmetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _hizmetService.GuncelleAsync(EntityyeDonustur(model));
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Hizmet güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        await KlinikListesiniHazirlaAsync(model.KlinikId);
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hizmet = await _hizmetService.GetirAsync(id);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [HttpPost]
    [ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _hizmetService.SilAsync(id);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Hizmet silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikListesiniHazirlaAsync(int? seciliId = null)
    {
        var klinikler = await _klinikService.TumunuGetirAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad), seciliId);
    }

    private static Hizmet EntityyeDonustur(HizmetFormViewModel model) => new()
    {
        Id = model.Id,
        KlinikId = model.KlinikId,
        Ad = model.Ad.Trim(),
        Aciklama = model.Aciklama,
        SureDakika = model.SureDakika,
        Ucret = model.Ucret
    };
}