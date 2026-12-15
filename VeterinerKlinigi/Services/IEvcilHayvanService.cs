using System.Security.Claims;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

// Her metot işlemi yapan kullanıcıyı (ClaimsPrincipal) alır.
// Sahiplik kontrolü burada yapılır; controller, API (8. gün) ve MCP (9. gün) aynı kuralı kullanır.
public interface IEvcilHayvanService
{
    Task<List<EvcilHayvan>> ListeleAsync(ClaimsPrincipal kullanici, string? arama = null, string? tur = null);
    Task<EvcilHayvan?> GetirAsync(int id, ClaimsPrincipal kullanici);
    Task<IslemSonucu> EkleAsync(EvcilHayvan hayvan, IFormFile? fotograf, ClaimsPrincipal kullanici);
    Task<IslemSonucu> GuncelleAsync(EvcilHayvan hayvan, IFormFile? fotograf, bool fotografiKaldir, ClaimsPrincipal kullanici);
    Task<IslemSonucu> SilAsync(int id, ClaimsPrincipal kullanici);

    Task<AsiKaydi?> AsiGetirAsync(int hayvanId, int asiId, ClaimsPrincipal kullanici);
    Task<IslemSonucu> AsiEkleAsync(AsiKaydi asi, ClaimsPrincipal kullanici);
    Task<IslemSonucu> AsiGuncelleAsync(AsiKaydi asi, ClaimsPrincipal kullanici);
    Task<IslemSonucu> AsiSilAsync(int hayvanId, int asiId, ClaimsPrincipal kullanici);
        // 8. gün: sonraki dozu gecikmiş ya da önümüzdeki "gunSayisi" gün içinde olan aşılar
    Task<List<AsiTakvimiDto>> AsiTakvimiAsync(ClaimsPrincipal kullanici, int gunSayisi, int? evcilHayvanId = null);
}