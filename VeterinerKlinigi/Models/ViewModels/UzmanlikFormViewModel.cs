using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

public class UzmanlikFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Uzmanlık adı zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string Ad { get; set; } = string.Empty;
}