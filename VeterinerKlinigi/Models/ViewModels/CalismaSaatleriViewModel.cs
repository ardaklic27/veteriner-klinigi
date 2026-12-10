using System.ComponentModel.DataAnnotations;
using VeterinerKlinigi.Helpers;

namespace VeterinerKlinigi.Models.ViewModels;

public class CalismaSaatleriViewModel
{
    public int KlinikId { get; set; }
    public string? KlinikAdi { get; set; }
    public List<CalismaSaatiSatiri> Satirlar { get; set; } = new();
}

public class CalismaSaatiSatiri : IValidatableObject
{
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; }

    [Display(Name = "Kapalı")]
    public bool KapaliMi { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!KapaliMi && Kapanis <= Acilis)
        {
            yield return new ValidationResult(
                $"{Bicim.GunAdi(Gun)}: kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(Kapanis) });
        }
    }
}