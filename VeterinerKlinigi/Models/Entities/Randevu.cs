using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Models.Enums;

namespace VeterinerKlinigi.Models.Entities;

public class Randevu
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan EvcilHayvan { get; set; } = null!;

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    public int HizmetId { get; set; }
    public Hizmet Hizmet { get; set; } = null!;

    [Display(Name = "Tarih / Saat")]
    public DateTime BaslangicZamani { get; set; }

    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public MuayeneNotu? MuayeneNotu { get; set; }

    // Veritabanına yazılmaz; çakışma kontrolünde kullanılır.
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
}