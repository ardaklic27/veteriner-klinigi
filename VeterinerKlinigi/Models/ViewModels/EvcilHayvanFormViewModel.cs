using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinigi.Models.ViewModels;

// Dikkat: Burada SahipId YOK. Kullanıcı formdan sahip gönderemez (over-posting koruması).
public class EvcilHayvanFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad zorunludur.")]
    [StringLength(50, ErrorMessage = "En fazla 50 karakter.")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lütfen bir tür seçin.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "En fazla 50 karakter.")]
    [Display(Name = "Irk")]
    public string? Irk { get; set; }

    // Soru işareti (DateOnly?) bilerek konuldu: alan boş gelirse Required'ın Türkçe mesajı çıksın
    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo zorunludur.")]
    [Range(0.01, 500, ErrorMessage = "Kilo 0,01 ile 500 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal? Kilo { get; set; }

    // Yüklenen dosya. İsteğe bağlı.
    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    [Display(Name = "Mevcut fotoğrafı kaldır")]
    public bool FotografiKaldir { get; set; }

    // Düzenleme sayfasında eski fotoğrafı göstermek için. Formdan alınmaz, controller doldurur.
    [BindNever]
    public string? MevcutFotografYolu { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Doğum tarihi ileri bir tarih olamaz.", new[] { nameof(DogumTarihi) });
        }
    }
}