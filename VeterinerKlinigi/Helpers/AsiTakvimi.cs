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

        // Aynı aşı daha sonra tekrar yapıldıysa bu kaydın hatırlatması artık geçersizdir
        var yenilendi = tumKayitlar.Any(diger =>
            diger.Id != asi.Id &&
            diger.YapildigiTarih > asi.YapildigiTarih &&
            Bicim.AyniMetin(diger.AsiAdi, asi.AsiAdi));

        if (yenilendi)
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
}