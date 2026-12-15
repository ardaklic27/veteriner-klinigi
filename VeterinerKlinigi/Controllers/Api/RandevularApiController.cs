using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.Enums;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api;

// MVC'deki RandevularController ile aynı servis, aynı kurallar; yalnızca HTML yerine JSON döner.
[ApiController]
[Route("api/randevular")]
[Authorize]
public class RandevularApiController : ControllerBase
{
    private const string PersonelRolleri = Roller.Admin + "," + Roller.Veteriner;

    private readonly IRandevuService _randevuService;

    public RandevularApiController(IRandevuService randevuService)
    {
        _randevuService = randevuService;
    }

    // GET /api/randevular?durum=Bekliyor&evcilHayvanId=3
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, int? evcilHayvanId)
    {
        var randevular = await _randevuService.ListeleAsync(User, durum, evcilHayvanId);
        return randevular.Select(RandevuDto.Olustur).ToList();
    }

    // GET /api/randevular/5   → 200 ya da 404 (başkasının randevusu da 404)
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await _randevuService.GetirAsync(id, User);
        if (randevu is null)
        {
            return NotFound();
        }

        return RandevuDto.Olustur(randevu);
    }

    // POST /api/randevular   gövde: { "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-16T10:00:00" }
    // 201 Created + Location başlığı | 400 eksik/geçersiz | 404 hayvan/hizmet yok | 409 saat dolu
    [HttpPost]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Olustur(RandevuOlusturDto model)
    {
        var randevu = new Randevu
        {
            EvcilHayvanId = model.EvcilHayvanId!.Value,
            HizmetId = model.HizmetId!.Value,
            VeterinerId = model.VeterinerId!.Value,
            BaslangicZamani = model.Baslangic!.Value,
            SahipNotu = string.IsNullOrWhiteSpace(model.SahipNotu) ? null : model.SahipNotu.Trim()
        };

        var sonuc = await _randevuService.OlusturAsync(randevu, User);
        if (!sonuc.Basarili)
        {
            return HataYaniti(sonuc);
        }

        // 201: yeni kaynak oluştu. Location başlığına yeni randevunun adresi yazılır: /api/randevular/12
        var olusan = await _randevuService.GetirAsync(randevu.Id, User);
        return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, RandevuDto.Olustur(olusan!));
    }

    // POST /api/randevular/5/onayla   (veteriner / admin)
    [HttpPost("{id:int}/onayla")]
    [Authorize(Roles = PersonelRolleri)]
    public Task<IActionResult> Onayla(int id) => DurumDegistir(id, _randevuService.OnaylaAsync);

    // POST /api/randevular/5/reddet   (veteriner / admin)
    [HttpPost("{id:int}/reddet")]
    [Authorize(Roles = PersonelRolleri)]
    public Task<IActionResult> Reddet(int id) => DurumDegistir(id, _randevuService.ReddetAsync);

    // POST /api/randevular/5/iptal    (hayvan sahibi)
    [HttpPost("{id:int}/iptal")]
    [Authorize(Roles = Roller.Uye)]
    public Task<IActionResult> IptalEt(int id) => DurumDegistir(id, _randevuService.IptalEtAsync);

    // Üç işlem aynı kalıpta: servisi çağır, hata varsa uygun kodu dön, yoksa randevunun yeni hâlini 200 ile dön.
    private async Task<IActionResult> DurumDegistir(int id, Func<int, ClaimsPrincipal, Task<IslemSonucu>> islem)
    {
        var sonuc = await islem(id, User);
        if (!sonuc.Basarili)
        {
            return HataYaniti(sonuc);
        }

        var randevu = await _randevuService.GetirAsync(id, User);
        return Ok(RandevuDto.Olustur(randevu!));
    }

    // Servisin hata türünü HTTP koduna çevirir. Gövde, standart "ProblemDetails" JSON'u: { "title", "status", "detail" }
    private ObjectResult HataYaniti(IslemSonucu sonuc)
    {
        var kod = sonuc.Tur switch
        {
            HataTuru.Bulunamadi => StatusCodes.Status404NotFound,
            HataTuru.Yasak => StatusCodes.Status403Forbidden,
            HataTuru.Cakisma => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(detail: sonuc.Hata, statusCode: kod);
    }
}