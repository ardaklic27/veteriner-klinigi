using System.Security.Claims;
using VeterinerKlinigi.Models.ViewModels;

namespace VeterinerKlinigi.Asistan;

public interface IAsistanService
{
    // mcpAdresi: kendi MCP sunucumuzun adresi (http://localhost:5172/mcp)
    // cerez: giriş yapan kullanıcının çerezi; MCP sunucusu kullanıcıyı bununla tanır
    Task<AsistanYaniti> YanitlaAsync(AsistanIstegi istek, ClaimsPrincipal kullanici, Uri mcpAdresi, string? cerez,
        CancellationToken iptal = default);
}