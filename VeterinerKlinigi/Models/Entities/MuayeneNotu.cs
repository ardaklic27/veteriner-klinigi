using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.Entities;

public class MuayeneNotu
{
    public int Id { get; set; }

    public int RandevuId { get; set; }
    public Randevu Randevu { get; set; } = null!;

    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(1000)]
    [Display(Name = "Teşhis")]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(2000)]
    [Display(Name = "Ek Notlar")]
    public string? Notlar { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
}