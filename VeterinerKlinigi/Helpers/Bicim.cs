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
}