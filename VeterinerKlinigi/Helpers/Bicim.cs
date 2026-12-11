using System.Globalization;

namespace VeterinerKlinigi.Helpers;

public static class Bicim
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";

    public static string GunAdi(DayOfWeek gun) => Tr.DateTimeFormat.GetDayName(gun);

    public static string Saat(TimeOnly saat) => saat.ToString("HH:mm");

    public static string Tarih(DateOnly tarih) => tarih.ToString("dd.MM.yyyy", Tr);

    // Pazartesi ilk gün olacak şekilde sıralama anahtarı (Pazartesi=0 ... Pazar=6)
    public static int HaftaSirasi(DayOfWeek gun) => ((int)gun + 6) % 7;
        // "Cerrahi", "cerrahi", "CERRAHİ" ve "CERRAHI" aynı kabul edilir; baştaki/sondaki boşluklar yok sayılır.
    // Türkçe kural İ/i eşleşmesini, genel (invariant) kural I/i eşleşmesini yakalar.
    public static bool AyniMetin(string? a, string? b)
    {
        a = a?.Trim();
        b = b?.Trim();
        return string.Compare(a, b, Tr, CompareOptions.IgnoreCase) == 0
            || string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase) == 0;
    }
}