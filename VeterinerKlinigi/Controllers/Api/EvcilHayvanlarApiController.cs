using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// Giriş şart. Üye kendi hayvanlarını, personel hepsini görür (kural EvcilHayvanService'te, 6. gün).
[ApiController]
[Route("api/evcilhayvanlar")]
[Authorize]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly IEvcilHayvanService _hayvanService;

    public EvcilHayvanlarApiController(IEvcilHayvanService hayvanService)
    {
        _hayvanService = hayvanService;
    }

    // GET /api/evcilhayvanlar?tur=Kedi
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele(string? tur)
    {
        var hayvanlar = await _hayvanService.ListeleAsync(User, tur: tur);
        return hayvanlar
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo))
            .ToList();
    }

    // GET /api/evcilhayvanlar/asi-takvimi?gun=30&evcilHayvanId=3
    // AŞI TAKVİMİ: sonraki dozu gecikmiş ya da önümüzdeki "gun" gün içinde olan aşılar.
    [HttpGet("asi-takvimi")]
    public async Task<ActionResult<List<AsiTakvimiDto>>> AsiTakvimiGetir(int gun = AsiTakvimi.UyariGunu, int? evcilHayvanId = null)
    {
        if (gun < 0 || gun > 365)
        {
            return Problem(detail: "gun 0 ile 365 arasında olmalıdır.", statusCode: StatusCodes.Status400BadRequest);
        }

        // Başkasının hayvanının Id'si yazılırsa boş liste değil 404: "böyle bir hayvan yok" (6. gündeki gibi)
        if (evcilHayvanId.HasValue && await _hayvanService.GetirAsync(evcilHayvanId.Value, User) is null)
        {
            return NotFound();
        }

        return await _hayvanService.AsiTakvimiAsync(User, gun, evcilHayvanId);
    }
}