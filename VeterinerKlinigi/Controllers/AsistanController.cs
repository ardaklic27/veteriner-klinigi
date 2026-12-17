using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Asistan;
using VeterinerKlinigi.Models.ViewModels;

namespace VeterinerKlinigi.Controllers;

// 10. gün: site içi yapay zekâ asistanı (Gemini + kendi MCP araçlarımız).
// Giriş zorunlu: asistan kullanıcının kimliğiyle çalışır, ücretsiz API kotası da boşa harcanmaz.
[Authorize]
public class AsistanController : Controller
{
    private readonly IAsistanService _asistanService;

    public AsistanController(IAsistanService asistanService)
    {
        _asistanService = asistanService;
    }

    // GET /Asistan: sohbet sayfası
    public IActionResult Index()
    {
        return View();
    }

    // POST /Asistan/Mesaj: sayfadaki JavaScript (fetch) çağırır, JSON alır ve JSON döner.
    // [FromBody]: veri form değil JSON gövde olarak gelir.
    // [ValidateAntiForgeryToken]: JavaScript anahtarı "RequestVerificationToken" başlığında gönderir (CSRF koruması).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Mesaj([FromBody] AsistanIstegi istek, CancellationToken iptal)
    {
        // Sunucu tarafı doğrulama: boş ya da çok uzun mesaj → 400
        if (!ModelState.IsValid)
        {
            var hata = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
            return BadRequest(new AsistanYaniti { Metin = string.IsNullOrEmpty(hata) ? "Geçersiz istek." : hata });
        }

        // Kendi MCP adresimiz (http://localhost:5172/mcp) ve kullanıcının çerezi.
        // MCP sunucusu çerezle kullanıcıyı tanır; araçlar yalnızca bu kullanıcının verisini döndürür.
        var mcpAdresi = new Uri($"{Request.Scheme}://{Request.Host}/mcp");
        var cerez = Request.Headers.Cookie.ToString();

        try
        {
            var yanit = await _asistanService.YanitlaAsync(istek, User, mcpAdresi, cerez, iptal);
            return Ok(yanit);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new AsistanYaniti { Metin = "Asistana şu an ulaşılamıyor. İnternet bağlantısını kontrol edip tekrar deneyin." });
        }
    }
}