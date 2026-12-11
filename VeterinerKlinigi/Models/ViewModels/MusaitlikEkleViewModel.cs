using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

public class MusaitlikEkleViewModel : IValidatableObject
{
    public int VeterinerId { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Bitis <= Baslangic)
        {
            yield return new ValidationResult("Bitiş saati başlangıç saatinden sonra olmalıdır.", new[] { nameof(Bitis) });
        }
    }
}