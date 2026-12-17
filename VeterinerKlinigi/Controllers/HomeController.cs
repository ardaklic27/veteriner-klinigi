using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

public class HomeController : Controller
{
    private readonly IHizmetService _hizmetService;

    // 10. gün: ana sayfada hizmet listesini göstermek için servis enjekte edildi (4. günde yazdığımız servis)
    public HomeController(IHizmetService hizmetService)
    {
        _hizmetService = hizmetService;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _hizmetService.TumunuGetirAsync();
        return View(hizmetler);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // 10. gün: 404 gibi hata kodları için Türkçe sayfa.
    // Program.cs'teki UseStatusCodePagesWithReExecute("/Home/Durum/{0}") gövdesi boş hata yanıtlarını buraya yönlendirir.
    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        ViewData["Kod"] = kod;
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}