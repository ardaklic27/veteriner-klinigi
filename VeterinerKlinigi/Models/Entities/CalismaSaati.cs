using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.Entities;

public class CalismaSaati
{
    public int Id { get; set; }

    public int KlinikId { get; set; }
    public Klinik Klinik { get; set; } = null!;

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Açılış")]
    public TimeOnly Acilis { get; set; }

    [Display(Name = "Kapanış")]
    public TimeOnly Kapanis { get; set; }

    [Display(Name = "Kapalı mı?")]
    public bool KapaliMi { get; set; }
}