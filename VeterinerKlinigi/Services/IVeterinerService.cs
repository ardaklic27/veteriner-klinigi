using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Services;

public interface IVeterinerService
{
    Task<List<Veteriner>> TumunuGetirAsync(int? klinikId = null, int? uzmanlikId = null, int? hizmetId = null);
    Task<Veteriner?> GetirAsync(int id);
    Task<IslemSonucu> EkleAsync(Veteriner veteriner, List<int> uzmanlikIdleri, List<int> hizmetIdleri, string? email, string? sifre);
    Task<IslemSonucu> GuncelleAsync(Veteriner veteriner, List<int> uzmanlikIdleri, List<int> hizmetIdleri, string? email, string? sifre);
    Task<IslemSonucu> SilAsync(int id);
    Task<IslemSonucu> MusaitlikEkleAsync(VeterinerMusaitlik musaitlik);
    Task<IslemSonucu> MusaitlikSilAsync(int veterinerId, int musaitlikId);
}