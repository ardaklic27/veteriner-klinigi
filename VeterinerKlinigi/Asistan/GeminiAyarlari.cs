namespace VeterinerKlinigi.Asistan;

// appsettings.json'daki "Gemini" bölümü bu sınıfa okunur.
// ApiKey depoya YAZILMAZ: geliştirmede "dotnet user-secrets" ile verilir (bilgisayarında, proje dışında saklanır).
public class GeminiAyarlari
{
    public string ApiKey { get; set; } = string.Empty;

    // Ücretsiz katmanda günlük istek sınırı en yüksek olan hafif model
    public string Model { get; set; } = "gemini-3.5-flash-lite";

    public string Adres { get; set; } = "https://generativelanguage.googleapis.com";

    // Bir soruda en fazla kaç tur araç çağrısı yapılsın (sonsuz döngüye karşı)
    public int EnFazlaAracTuru { get; set; } = 5;
}