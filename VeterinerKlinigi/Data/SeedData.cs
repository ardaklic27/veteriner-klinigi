using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Constants;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Data;

public static class SeedData
{
    // Ödev dokümanında belirtilen admin bilgileri
    private const string AdminEmail = "b241210072@sakarya.edu.tr";
    private const string AdminSifre = "sau";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in Roller.Tumu)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                AdSoyad = "Sistem Yöneticisi"
            };

            var sonuc = await userManager.CreateAsync(admin, AdminSifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin hesabı oluşturulamadı: {hatalar}");
            }
        }

        if (!await userManager.IsInRoleAsync(admin, Roller.Admin))
        {
            await userManager.AddToRoleAsync(admin, Roller.Admin);
        }
    }
}