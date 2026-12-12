using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

public class AsiKaydiFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "En fazla 100 karakter.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Aşının yapıldığı tarih zorunludur.")]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? YapildigiTarih { get; set; }

    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Aşı tarihi ileri bir tarih olamaz.", new[] { nameof(YapildigiTarih) });
        }

        if (SonrakiDozTarihi.HasValue && YapildigiTarih.HasValue && SonrakiDozTarihi <= YapildigiTarih)
        {
            yield return new ValidationResult("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", new[] { nameof(SonrakiDozTarihi) });
        }
    }
}