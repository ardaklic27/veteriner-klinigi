namespace VeterinerKlinigi.Services;

public interface IFotografService
{
    // Başarılıysa (Yol, null), değilse (null, Hata) döner
    Task<(string? Yol, string? Hata)> KaydetAsync(IFormFile dosya);
    void Sil(string? yol);
}