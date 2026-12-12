using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.ViewModels;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

// Giriş yapmayan kimse bu sayfalara giremez. Kimin hangi hayvanı göreceğine servis karar verir.
[Authorize]
public class EvcilHayvanlarController : Controller
{
    private readonly IEvcilHayvanService _hayvanService;

    public EvcilHayvanlarController(IEvcilHayvanService hayvanService)
    {
        _hayvanService = hayvanService;
    }

    // /EvcilHayvanlar?arama=pamuk&tur=Kedi
    public async Task<IActionResult> Index(string? arama, string? tur)
    {
        ViewBag.Turler = new SelectList(HayvanTurleri.Tumu, tur);
        ViewBag.Arama = arama;
        return View(await _hayvanService.ListeleAsync(User, arama, tur));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, User);

        // Başkasının hayvanıysa da "yok" deriz (404). 403 deseydik "böyle bir hayvan var" bilgisini vermiş olurduk.
        return hayvan is null ? NotFound() : View(hayvan);
    }

    // Yalnızca Üye kendi adına hayvan ekler. Admin/Veteriner eklerse hayvan onların adına kaydolurdu.
    [HttpGet]
    [Authorize(Roles = Roller.Uye)]
    public IActionResult Ekle()
    {
        ViewBag.Turler = new SelectList(HayvanTurleri.Tumu);
        return View("Form", new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(EvcilHayvanFormViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _hayvanService.EkleAsync(EntityyeDonustur(model), model.Fotograf, User);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"{model.Ad} eklendi. Şimdi aşı kayıtlarını girebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        ViewBag.Turler = new SelectList(HayvanTurleri.Tumu, model.Tur);
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, User);
        if (hayvan is null)
        {
            return NotFound();
        }

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };

        ViewBag.Turler = new SelectList(HayvanTurleri.Tumu, model.Tur);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle([FromRoute] int id, EvcilHayvanFormViewModel model)
    {
        // [FromRoute]: id yalnızca adres çubuğundan okunur. Yazmasaydık formdaki "Id" alanı onun yerine geçerdi
        // ve bu karşılaştırma hep eşit çıkardı. Adres ile formdaki id aynı olmalı.
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _hayvanService.GuncelleAsync(EntityyeDonustur(model), model.Fotograf, model.FotografiKaldir, User);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"{model.Ad} güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        // Form hatalıysa eski fotoğrafı tekrar göstermek için veritabanından okuruz (formdaki gizli alana güvenmeyiz)
        model.MevcutFotografYolu = (await _hayvanService.GetirAsync(id, User))?.FotografYolu;
        ViewBag.Turler = new SelectList(HayvanTurleri.Tumu, model.Tur);
        return View("Form", model);
    }

    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _hayvanService.GetirAsync(id, User);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpPost]
    [ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var sonuc = await _hayvanService.SilAsync(id, User);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Evcil hayvan silindi.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------- Aşı kayıtları (Detay sayfasından) ----------

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiEkle(AsiKaydiFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Hata"] = string.Join(" ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
        }
        else
        {
            var sonuc = await _hayvanService.AsiEkleAsync(AsiEntityyeDonustur(model), User);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = $"\"{model.AsiAdi}\" aşısı eklendi.";
            }
            else
            {
                TempData["Hata"] = sonuc.Hata;
            }
        }

        return RedirectToAction(nameof(Detay), new { id = model.EvcilHayvanId });
    }

    // /EvcilHayvanlar/AsiDuzenle/5?asiId=12  (5 = hayvan, 12 = aşı kaydı)
    [HttpGet]
    public async Task<IActionResult> AsiDuzenle(int id, int asiId)
    {
        var asi = await _hayvanService.AsiGetirAsync(id, asiId, User);
        if (asi is null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = asi.EvcilHayvan.Ad;
        return View(new AsiKaydiFormViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiDuzenle([FromRoute] int id, [FromQuery] int asiId, AsiKaydiFormViewModel model)
    {
        if (id != model.EvcilHayvanId || asiId != model.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _hayvanService.AsiGuncelleAsync(AsiEntityyeDonustur(model), User);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Detay), new { id });
            }
            ModelState.AddModelError(string.Empty, sonuc.Hata!);
        }

        var hayvan = await _hayvanService.GetirAsync(id, User);
        if (hayvan is null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsiSil(int id, int asiId)
    {
        var sonuc = await _hayvanService.AsiSilAsync(id, asiId, User);
        if (sonuc.Basarili)
        {
            TempData["Basari"] = "Aşı kaydı silindi.";
        }
        else
        {
            TempData["Hata"] = sonuc.Hata;
        }

        return RedirectToAction(nameof(Detay), new { id });
    }

    private static EvcilHayvan EntityyeDonustur(EvcilHayvanFormViewModel model) => new()
    {
        Id = model.Id,
        Ad = model.Ad.Trim(),
        Tur = model.Tur,
        Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim(),
        DogumTarihi = model.DogumTarihi!.Value, // ModelState geçerliyse boş olamaz ([Required])
        Kilo = model.Kilo!.Value
    };

    private static AsiKaydi AsiEntityyeDonustur(AsiKaydiFormViewModel model) => new()
    {
        Id = model.Id,
        EvcilHayvanId = model.EvcilHayvanId,
        AsiAdi = model.AsiAdi.Trim(),
        YapildigiTarih = model.YapildigiTarih!.Value,
        SonrakiDozTarihi = model.SonrakiDozTarihi
    };
}