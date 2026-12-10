using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class KliniklerController : Controller
{
    private readonly IKlinikService _klinikService;

    public KliniklerController(IKlinikService klinikService)
    {
        _klinikService = klinikService;
    }

    public async Task<IActionResult> Index()
    {
        return View(await _klinikService.TumunuGetirAsync());
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View("Form", new KlinikFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KlinikFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        await _klinikService.EkleAsync(new Klinik
        {
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon
        });

        TempData["Basari"] = $"\"{model.Ad}\" eklendi. Çalışma saatlerini kontrol etmeyi unutmayın.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _klinikService.GetirAsync(id);
        if (klinik is null)
        {
            return NotFound();
        }

        return View("Form", new KlinikFormViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KlinikFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var guncellendi = await _klinikService.GuncelleAsync(new Klinik
        {
            Id = model.Id,
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon
        });

        if (!guncellendi)
        {
            return NotFound();
        }

        TempData["Basari"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var klinik = await _klinikService.GetirAsync(id);
        return klinik is null ? NotFound() : View(klinik);
    }

    [HttpPost]
    [ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _klinikService.SilAsync(id);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Klinik silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> CalismaSaatleri(int id)
    {
        var klinik = await _klinikService.GetirAsync(id);
        if (klinik is null)
        {
            return NotFound();
        }

        var model = new CalismaSaatleriViewModel
        {
            KlinikId = klinik.Id,
            KlinikAdi = klinik.Ad,
            Satirlar = klinik.CalismaSaatleri
                .Select(c => new CalismaSaatiSatiri
                {
                    Gun = c.Gun,
                    Acilis = c.Acilis,
                    Kapanis = c.Kapanis,
                    KapaliMi = c.KapaliMi
                })
                .ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatleri(CalismaSaatleriViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var saatler = model.Satirlar.Select(s => new CalismaSaati
        {
            Gun = s.Gun,
            Acilis = s.Acilis,
            Kapanis = s.Kapanis,
            KapaliMi = s.KapaliMi
        });

        var guncellendi = await _klinikService.CalismaSaatleriniGuncelleAsync(model.KlinikId, saatler);
        if (!guncellendi)
        {
            return NotFound();
        }

        TempData["Basari"] = "Çalışma saatleri kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}