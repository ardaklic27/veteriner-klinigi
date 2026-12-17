using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.ViewModels;

// 10. gün: sohbet sayfası ile sunucu arasında giden/gelen JSON.

// Sohbetteki tek bir mesaj. Rol: "user" (kullanıcı) ya da "model" (asistan). Gemini bu iki adı kullanıyor.
public class SohbetMesaji
{
    [Required]
    [RegularExpression("^(user|model)$")]
    public string Rol { get; set; } = "user";

    [Required]
    [StringLength(10000)]
    public string Metin { get; set; } = string.Empty;
}

// Tarayıcının gönderdiği istek: yeni mesaj + önceki konuşma (asistan önceki mesajları hatırlasın diye)
public class AsistanIstegi
{
    [Required(ErrorMessage = "Mesaj boş olamaz.")]
    [StringLength(1000, ErrorMessage = "Mesaj en fazla 1000 karakter olabilir.")]
    public string Mesaj { get; set; } = string.Empty;

    [MaxLength(20)]
    public List<SohbetMesaji> Gecmis { get; set; } = new();
}

// Sunucunun döndürdüğü cevap
public class AsistanYaniti
{
    public string Metin { get; set; } = string.Empty;

    // Asistanın bu cevap için çağırdığı MCP araçları (sayfada küçük rozet olarak gösterilir)
    public List<string> KullanilanAraclar { get; set; } = new();

    // Araçların döndürdüğü veriler (id'ler dahil), kısaltılmış. Sayfada GÖSTERİLMEZ; tarayıcı bunu geçmişe ekler ki
    // bir sonraki soruda asistan "hangi veteriner, hangi id" bilgisini hatırlasın (ör. "14:00'a al" dediğinde).
    public string? AracOzeti { get; set; }
}
