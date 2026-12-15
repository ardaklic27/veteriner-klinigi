using System.Security.Claims;
using VeterinerKlinigi.Models.Dtos;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Services;

// Randevu kuralları tek yerde: çakışma kontrolü, onay akışı ve muayene notu.
// 8. gündeki REST API ve 9. gündeki MCP aracı (randevu_olustur, uygun_saatler) da bu servisi kullanacak.
public interface IRandevuService
{
    Task<List<Randevu>> ListeleAsync(ClaimsPrincipal kullanici, RandevuDurumu? durum = null, int? evcilHayvanId = null);
    Task<Randevu?> GetirAsync(int id, ClaimsPrincipal kullanici);

    Task<List<Veteriner>> HizmetiVerenVeterinerlerAsync(int hizmetId);
    Task<List<TimeOnly>> UygunSaatleriGetirAsync(int veterinerId, int hizmetId, DateOnly tarih);
    Task<IslemSonucu> OlusturAsync(Randevu randevu, ClaimsPrincipal kullanici);

    Task<IslemSonucu> OnaylaAsync(int id, ClaimsPrincipal kullanici);
    Task<IslemSonucu> ReddetAsync(int id, ClaimsPrincipal kullanici);
    Task<IslemSonucu> IptalEtAsync(int id, ClaimsPrincipal kullanici);

    Task<IslemSonucu> MuayeneNotuKaydetAsync(MuayeneNotu not, ClaimsPrincipal kullanici);

    // 8. gün: tamamlanan randevulardan hizmet bazlı ciro (yalnızca admin çağırır, controller'da [Authorize(Roles = "Admin")])
    Task<CiroRaporuDto> HizmetBazliCiroAsync(DateOnly? baslangic, DateOnly? bitis);
}