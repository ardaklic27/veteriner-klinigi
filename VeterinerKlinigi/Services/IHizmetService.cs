using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public interface IHizmetService
{
    Task<List<Hizmet>> TumunuGetirAsync(int? klinikId = null);
    Task<Hizmet?> GetirAsync(int id);
    Task<IslemSonucu> EkleAsync(Hizmet hizmet);
    Task<IslemSonucu> GuncelleAsync(Hizmet hizmet);
    Task<IslemSonucu> SilAsync(int id);
}