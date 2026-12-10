namespace VeterinerKlinigi.Services;

public record IslemSonucu(bool Basarili, string? Hata = null)
{
    public static IslemSonucu Tamam() => new(true);
    public static IslemSonucu Basarisiz(string hata) => new(false, hata);
}
