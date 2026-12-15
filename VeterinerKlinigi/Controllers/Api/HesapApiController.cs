using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Controllers.Api;

// API'de giriş: sitedeki girişle AYNI çerez (cookie) kullanılır.
// Tarayıcıda siteye giriş yaptıysan API'yi de giriş yapmış olarak çağırırsın; curl ise çerezi bir dosyada saklar.
[ApiController]
[Route("api/hesap")]
public class HesapApiController : ControllerBase
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public HesapApiController(SignInManager<ApplicationUser> signInManager, UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    // POST /api/hesap/giris   gövde: { "email": "test@test.com", "sifre": "123" }
    // 200 + kullanıcı bilgisi | 400 alan eksik | 401 e-posta/şifre yanlış
    [HttpPost("giris")]
    public async Task<IActionResult> Giris(GirisDto model)
    {
        // [ApiController] sayesinde model geçersizse buraya hiç gelinmez, otomatik 400 döner.
        var sonuc = await _signInManager.PasswordSignInAsync(model.Email, model.Sifre, isPersistent: false, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            return Problem(detail: "E-posta veya şifre hatalı.", statusCode: StatusCodes.Status401Unauthorized);
        }

        var kullanici = await _userManager.FindByEmailAsync(model.Email);
        return Ok(new KullaniciDto(kullanici!.Email!, kullanici.AdSoyad, await _userManager.GetRolesAsync(kullanici)));
    }

    // POST /api/hesap/cikis   → 204 (gövde yok)
    [HttpPost("cikis")]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    // GET /api/hesap/ben   → giriş yapan kim? Giriş yoksa 401.
    [HttpGet("ben")]
    [Authorize]
    public async Task<IActionResult> Ben()
    {
        var kullanici = await _userManager.FindByIdAsync(User.KullaniciId());
        if (kullanici is null)
        {
            return Unauthorized(); // Çerez eski, kullanıcı silinmiş
        }

        return Ok(new KullaniciDto(kullanici.Email!, kullanici.AdSoyad, await _userManager.GetRolesAsync(kullanici)));
    }
}