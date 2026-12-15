using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Helpers;

public static class AsiTakvimi
{
    // Sonraki doz bu kadar gün içindeyse "Yaklaşıyor" denir
    public const int UyariGunu = 30;

    // Bir aşı kaydının sonraki dozunun durumu: metin ve Bootstrap rozet rengi
    public static (string Metin, string Renk) Durum(AsiKaydi asi, IEnumerable<AsiKaydi> tumKayitlar, DateOnly bugun)
    {
        if (asi.SonrakiDozTarihi is null)
        {
            return ("Tek doz", "secondary");
        }

        if (Yenilendi(asi, tumKayitlar))
        {
            return ("Yenilendi", "secondary");
        }

        var kalanGun = asi.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber;

        if (kalanGun < 0)
        {
            return ($"{-kalanGun} gün gecikti", "danger");
        }

        if (kalanGun <= UyariGunu)
        {
            return (kalanGun == 0 ? "Bugün" : $"{kalanGun} gün kaldı", "warning");
        }

        return ("Zamanı var", "success");
    }

    // Aynı aşı daha sonra tekrar yapıldıysa bu kaydın hatırlatması artık geçersizdir.
    // (8. gün: Durum'un içinden ayrı metoda alındı, API'deki aşı takvimi de kullanıyor.)
    public static bool Yenilendi(AsiKaydi asi, IEnumerable<AsiKaydi> tumKayitlar)
    {
        return tumKayitlar.Any(diger =>
            diger.Id != asi.Id &&
            diger.EvcilHayvanId == asi.EvcilHayvanId &&
            diger.YapildigiTarih > asi.YapildigiTarih &&
            Bicim.AyniMetin(diger.AsiAdi, asi.AsiAdi));
    }
}