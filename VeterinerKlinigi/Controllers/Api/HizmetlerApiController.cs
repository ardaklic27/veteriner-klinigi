using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// Hizmetler herkese açık (giriş gerekmez): ziyaretçi hangi hizmetlerin ne kadar sürdüğünü ve ücretini görebilir.
[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly IHizmetService _hizmetService;

    public HizmetlerApiController(IHizmetService hizmetService)
    {
        _hizmetService = hizmetService;
    }

    // GET /api/hizmetler?klinikId=1&enFazlaUcret=1000
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele(int? klinikId, decimal? enFazlaUcret)
    {
        var hizmetler = await _hizmetService.TumunuGetirAsync(klinikId);

        return hizmetler
            .Where(h => enFazlaUcret is null || h.Ucret <= enFazlaUcret) // filtre verilmediyse hepsi
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Klinik.Ad, h.SureDakika, h.Ucret))
            .ToList();
    }
}