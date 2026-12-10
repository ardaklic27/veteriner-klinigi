using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public interface IKlinikService
{
    Task<List<Klinik>> TumunuGetirAsync();
    Task<Klinik?> GetirAsync(int id);
    Task<Klinik> EkleAsync(Klinik klinik);
    Task<bool> GuncelleAsync(Klinik klinik);
    Task<IslemSonucu> SilAsync(int id);
    Task<bool> CalismaSaatleriniGuncelleAsync(int klinikId, IEnumerable<CalismaSaati> saatler);
}