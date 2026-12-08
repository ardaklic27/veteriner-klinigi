using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.Entities;

public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner Veteriner { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }
}