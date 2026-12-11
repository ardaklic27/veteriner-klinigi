using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public interface IUzmanlikService
{
    Task<List<Uzmanlik>> TumunuGetirAsync();
    Task<Uzmanlik?> GetirAsync(int id);
    Task<IslemSonucu> EkleAsync(Uzmanlik uzmanlik);
    Task<IslemSonucu> GuncelleAsync(Uzmanlik uzmanlik);
    Task<IslemSonucu> SilAsync(int id);
}