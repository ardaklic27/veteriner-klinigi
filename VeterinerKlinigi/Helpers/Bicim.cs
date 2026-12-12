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

        // Doğum tarihinden bugüne: "4 aylık", "2 yaşında", "1 yaş 3 aylık"
    public static string Yas(DateOnly dogumTarihi)
    {
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var ay = (bugun.Year - dogumTarihi.Year) * 12 + bugun.Month - dogumTarihi.Month;
        if (bugun.Day < dogumTarihi.Day)
        {
            ay--; // Ayın günü henüz gelmediyse o ay dolmamıştır
        }

        if (ay < 1) return "1 aylıktan küçük";
        if (ay < 12) return $"{ay} aylık";
        return ay % 12 == 0 ? $"{ay / 12} yaşında" : $"{ay / 12} yaş {ay % 12} aylık";
    }

    public static string Kilo(decimal kilo) => kilo.ToString("0.##", Tr) + " kg";

    // "pamuk" araması "Pamuk"u, "çakıl" araması "ÇAKIL"ı bulur (Türkçe kurala göre, büyük/küçük harf duyarsız)
    public static bool Iceriyor(string? metin, string aranan)
    {
        return metin is not null
            && Tr.CompareInfo.IndexOf(metin, aranan.Trim(), CompareOptions.IgnoreCase) >= 0;
    }
}