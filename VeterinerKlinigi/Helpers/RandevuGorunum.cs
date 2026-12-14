using System.Globalization;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Helpers;

// Randevu durumunun ekrandaki Türkçe adı ve Bootstrap rozet rengi
public static class RandevuGorunum
{
    private static readonly CultureInfo Tr = new("tr-TR");

    public static string Metin(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Onay bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal edildi",
        _ => durum.ToString()
    };

    public static string Renk(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "warning",
        RandevuDurumu.Onaylandi => "primary",
        RandevuDurumu.Reddedildi => "danger",
        RandevuDurumu.Tamamlandi => "success",
        _ => "secondary"
    };

    // "15.12.2026 Salı 10:30"
    public static string Zaman(DateTime zaman) => zaman.ToString("dd.MM.yyyy dddd HH:mm", Tr);
}