using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Helpers;

// 10. gün: Identity'nin hata mesajları varsayılan olarak İngilizce ("Email 'x' is already taken.").
// Bu sınıf kayıt formunda ve veteriner hesabı açarken görünen mesajları Türkçeleştirir.
// Program.cs'te .AddErrorDescriber<TurkceIdentityHatalari>() ile Identity'ye tanıtılır.
public class TurkceIdentityHatalari : IdentityErrorDescriber
{
    // Kullanıcı adı = e-posta olduğu için iki hata aynı anda gelir; metinleri aynı, controller tekrarı atar.
    public override IdentityError DuplicateUserName(string userName) =>
        new() { Code = nameof(DuplicateUserName), Description = $"{userName} adresiyle zaten bir hesap var." };

    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = $"{email} adresiyle zaten bir hesap var." };

    public override IdentityError InvalidEmail(string? email) =>
        new() { Code = nameof(InvalidEmail), Description = $"'{email}' geçerli bir e-posta adresi değil." };

    public override IdentityError InvalidUserName(string? userName) =>
        new() { Code = nameof(InvalidUserName), Description = $"'{userName}' kullanıcı adı olarak kullanılamaz (yalnızca harf, rakam ve @ . - _ +)." };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalıdır." };

    public override IdentityError PasswordMismatch() =>
        new() { Code = nameof(PasswordMismatch), Description = "Şifre hatalı." };

    public override IdentityError DuplicateRoleName(string role) =>
        new() { Code = nameof(DuplicateRoleName), Description = $"'{role}' rolü zaten var." };

    public override IdentityError UserAlreadyInRole(string role) =>
        new() { Code = nameof(UserAlreadyInRole), Description = $"Kullanıcı zaten '{role}' rolünde." };

    public override IdentityError DefaultError() =>
        new() { Code = nameof(DefaultError), Description = "Bilinmeyen bir hata oluştu." };
}