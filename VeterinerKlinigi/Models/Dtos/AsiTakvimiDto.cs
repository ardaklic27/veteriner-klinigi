namespace VeterinerKlinigi.Models.Dtos;

// Aşı takvimindeki bir satır: hangi hayvanın hangi aşısının sonraki dozu ne zaman
public record AsiTakvimiDto(
    int EvcilHayvanId,
    string EvcilHayvan,
    string AsiAdi,
    DateOnly SonYapildigiTarih,
    DateOnly SonrakiDozTarihi,
    int KalanGun,      // eksi ise gecikmiş: -3 = 3 gün gecikti
    bool Gecikti,
    string Durum);     // ekrandaki rozetle aynı metin: "3 gün gecikti", "Bugün", "12 gün kaldı"