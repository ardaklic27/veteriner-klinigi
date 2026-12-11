using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class UzmanliklarController : Controller
{
    private readonly IUzmanlikService _uzmanlikService;

    public UzmanliklarController(IUzmanlikService uzmanlikService)
    {
        _uzmanlikService = uzmanlikService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _uzmanlikService.TumunuGetirAsync());
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View("Form", new UzmanlikFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(UzmanlikFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _uzmanlikService.EkleAsync(new Uzmanlik { Ad = model.Ad.Trim() });
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"\"{model.Ad}\" eklendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var uzmanlik = await _uzmanlikService.GetirAsync(id);
        if (uzmanlik is null)
        {
            return NotFound();
        }

        return View("Form", new UzmanlikFormViewModel { Id = uzmanlik.Id, Ad = uzmanlik.Ad });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, UzmanlikFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _uzmanlikService.GuncelleAsync(new Uzmanlik { Id = model.Id, Ad = model.Ad.Trim() });
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Uzmanlık güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var uzmanlik = await _uzmanlikService.GetirAsync(id);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpPost]
    [ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _uzmanlikService.SilAsync(id);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Uzmanlık silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Index));
    }
}