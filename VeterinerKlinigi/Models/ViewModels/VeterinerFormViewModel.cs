using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Models.ViewModels;

public class VeterinerFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Lütfen bir klinik seçin.")]
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20)]
    public string? Telefon { get; set; }

    // İşaretlenen kutuların id'leri (aynı name ile gelen değerler listeye bağlanır)
    public List<int> SeciliUzmanlikIdleri { get; set; } = new();
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    // Giriş hesabı (isteğe bağlı)
    public string? MevcutHesapEmail { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    [Display(Name = "Giriş E-postası")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [Display(Name = "Şifre")]
    public string? Sifre { get; set; }

    // Formdaki kutucuklar için seçenekler. Formdan gelmez, controller doldurur.
    [BindNever, ValidateNever]
    public List<Uzmanlik> TumUzmanliklar { get; set; } = new();

    [BindNever, ValidateNever]
    public List<Hizmet> TumHizmetler { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Email) && string.IsNullOrEmpty(Sifre))
        {
            yield return new ValidationResult("Hesap açmak için şifre de girin.", new[] { nameof(Sifre) });
        }

        if (string.IsNullOrWhiteSpace(Email) && !string.IsNullOrEmpty(Sifre))
        {
            yield return new ValidationResult("Hesap açmak için e-posta da girin.", new[] { nameof(Email) });
        }
    }
}