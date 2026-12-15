using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Models.Dtos;

// API'nin döndürdüğü randevu. Durum JSON'da metin olarak yazılır: "Bekliyor", "Onaylandi" ...
public record RandevuDto(
    int Id,
    int EvcilHayvanId,
    string EvcilHayvan,
    int VeterinerId,
    string Veteriner,
    int HizmetId,
    string Hizmet,
    DateTime Baslangic,
    DateTime Bitis,
    int SureDakika,
    decimal Ucret,
    RandevuDurumu Durum,
    string? SahipNotu)
{
    // Entity → DTO dönüşümü tek yerde. Randevu; EvcilHayvan, Veteriner ve Hizmet Include edilmiş olmalı.
    public static RandevuDto Olustur(Randevu r) => new(
        r.Id,
        r.EvcilHayvanId, r.EvcilHayvan.Ad,
        r.VeterinerId, r.Veteriner.AdSoyad,
        r.HizmetId, r.Hizmet.Ad,
        r.BaslangicZamani, r.BitisZamani,
        r.SureDakika, r.Ucret, r.Durum, r.SahipNotu);
}

// API ile randevu alırken gönderilen JSON. Durum, Ucret, SureDakika burada YOK (over-posting koruması, 7. gündeki gibi).
public class RandevuOlusturDto
{
    [Required(ErrorMessage = "Evcil hayvan zorunludur.")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet zorunludur.")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner zorunludur.")]
    public int? VeterinerId { get; set; }

    // Örnek: "2026-12-16T10:00:00"
    [Required(ErrorMessage = "Başlangıç zamanı zorunludur.")]
    public DateTime? Baslangic { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    public string? SahipNotu { get; set; }
}