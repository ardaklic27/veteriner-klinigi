using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.Dtos;

// POST /api/hesap/giris gövdesi: { "email": "...", "sifre": "..." }
public class GirisDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}

// Giriş yapan kullanıcı hakkında API'nin verdiği bilgi
public record KullaniciDto(string Email, string AdSoyad, IList<string> Roller);