namespace VeterinerKlinigi.Services;

// Hatanın türü. MVC sayfaları yalnızca mesajı gösterir; REST API bu türe bakıp doğru HTTP kodunu seçer.
public enum HataTuru
{
    Gecersiz,   // 400 Bad Request: gönderilen bilgi kurala uymuyor
    Bulunamadi, // 404 Not Found: kayıt yok ya da bu kullanıcı göremiyor
    Yasak,      // 403 Forbidden: kayıt görünüyor ama bu işlemi yapmaya yetkisi yok
    Cakisma     // 409 Conflict: istek doğru ama kaydın şu anki durumuyla çakışıyor (saat dolu, randevu zaten onaylı)
}

// Tur verilmezse Gecersiz sayılır; böylece 4.-7. günlerdeki Basarisiz(...) çağrılarının hiçbiri değişmez.
public record IslemSonucu(bool Basarili, string? Hata = null, HataTuru Tur = HataTuru.Gecersiz)
{
    public static IslemSonucu Tamam() => new(true);
    public static IslemSonucu Basarisiz(string hata) => new(false, hata);
    public static IslemSonucu Bulunamadi(string hata) => new(false, hata, HataTuru.Bulunamadi);
    public static IslemSonucu Yasak(string hata) => new(false, hata, HataTuru.Yasak);
    public static IslemSonucu Cakisma(string hata) => new(false, hata, HataTuru.Cakisma);
}