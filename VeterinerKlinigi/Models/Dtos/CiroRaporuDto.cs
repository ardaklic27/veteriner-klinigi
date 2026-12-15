namespace VeterinerKlinigi.Models.Dtos;

// Bir hizmetin ciro satırı
public record HizmetCiroDto(
    int HizmetId,
    string Hizmet,
    int RandevuSayisi,
    decimal ToplamCiro,
    decimal OrtalamaUcret);

// Raporun tamamı: tarih aralığı, genel toplam ve hizmet bazlı satırlar
public record CiroRaporuDto(
    DateOnly? Baslangic,
    DateOnly? Bitis,
    int ToplamRandevu,
    decimal GenelToplam,
    List<HizmetCiroDto> Hizmetler);