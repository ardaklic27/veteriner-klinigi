using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

// Randevu formu. Süre, ücret ve durum burada YOK: onları sunucu belirler (over-posting koruması).
public class RandevuAlViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçin.")]
    [Display(Name = "Evcil Hayvan")]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin.")]
    [Display(Name = "Hizmet")]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Listeden bir saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }

    [StringLength(500, ErrorMessage = "Not en fazla 500 karakter olabilir.")]
    [Display(Name = "Notunuz")]
    public string? SahipNotu { get; set; }
}