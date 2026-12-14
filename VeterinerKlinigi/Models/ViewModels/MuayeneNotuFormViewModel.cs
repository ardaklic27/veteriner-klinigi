using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

public class MuayeneNotuFormViewModel
{
    public int RandevuId { get; set; }

    [Required(ErrorMessage = "Teşhis zorunludur.")]
    [StringLength(1000, ErrorMessage = "Teşhis en fazla 1000 karakter olabilir.")]
    [Display(Name = "Teşhis")]
    public string Teshis { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Tedavi en fazla 1000 karakter olabilir.")]
    [Display(Name = "Uygulanan Tedavi")]
    public string? Tedavi { get; set; }

    [StringLength(2000, ErrorMessage = "Notlar en fazla 2000 karakter olabilir.")]
    [Display(Name = "Ek Notlar")]
    public string? Notlar { get; set; }
}