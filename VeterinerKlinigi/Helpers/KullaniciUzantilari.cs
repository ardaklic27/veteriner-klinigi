using System.Security.Claims;
using VeterinerKlinigi.Constants;

namespace VeterinerKlinigi.Helpers;

// "this ClaimsPrincipal" sayesinde controller'da User.KullaniciId() ve User.PersonelMi() diye çağrılır.
public static class KullaniciUzantilari
{
    // Giriş yapan kullanıcının AspNetUsers tablosundaki Id'si (giriş çerezinin içinde saklanır)
    public static string KullaniciId(this ClaimsPrincipal kullanici)
    {
        return kullanici.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Giriş yapılmamış.");
    }

    // Admin ve Veteriner "personel" sayılır: bütün hayvanları görebilir.
    public static bool PersonelMi(this ClaimsPrincipal kullanici)
    {
        return kullanici.IsInRole(Roller.Admin) || kullanici.IsInRole(Roller.Veteriner);
    }
}