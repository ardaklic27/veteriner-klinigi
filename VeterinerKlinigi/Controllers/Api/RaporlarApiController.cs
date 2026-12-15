using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// Raporlar yalnızca admin için. Giriş yoksa 401, giriş var ama admin değilse 403.
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly IRandevuService _randevuService;

    public RaporlarApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    // GET /api/raporlar/ciro?baslangic=2026-12-01&bitis=2026-12-31   (ikisi de isteğe bağlı)
    // HİZMET BAZLI CİRO: tamamlanan randevuların hizmete göre sayısı, toplamı ve ortalaması.
    [HttpGet("ciro")]
    public async Task<ActionResult<CiroRaporuDto>> Ciro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis)
        {
            return Problem(detail: "Başlangıç tarihi bitiş tarihinden sonra olamaz.", statusCode: StatusCodes.Status400BadRequest);
        }

        return await _randevuService.HizmetBazliCiroAsync(baslangic, bitis);
    }
}