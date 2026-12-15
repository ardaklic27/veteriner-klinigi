using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.Entities;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Kimlik doğrulama (Identity) + roller
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // REST API (8. gün): /api ile başlayan isteklerde giriş sayfasına YÖNLENDİRME (302) yapma,
    // doğrudan 401 (giriş yok) veya 403 (yetki yok) dön. Bir program HTML giriş sayfasıyla ne yapacağını bilemez.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
});

// Servis katmanı: iş kuralları burada. MVC, REST API ve MCP aynı servisleri kullanır.
// Scoped = her HTTP isteği için bir örnek (DbContext ile aynı ömür).
builder.Services.AddScoped<IKlinikService, KlinikService>();
builder.Services.AddScoped<IHizmetService, HizmetService>();
builder.Services.AddScoped<IUzmanlikService, UzmanlikService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IFotografService, FotografService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // Enum'lar JSON'da sayı değil metin: "durum": "Bekliyor" (0 değil)
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Türkçe harfler olduğu gibi yazılsın: "Kısırlaştırma" ("K\u0131s\u0131rla..." değil)
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
    });

var app = builder.Build();

await SeedData.InitializeAsync(app.Services);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Sayılar her yerde nokta ile okunur/yazılır (750.50).
// Mac Türkçe olduğunda sunucu virgül beklerdi, tarayıcı doğrulaması ise nokta bekler; bu ayar ikisini eşitler.
var kultur = CultureInfo.InvariantCulture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = new[] { kultur },
    SupportedUICultures = new[] { kultur }
});

app.UseHttpsRedirection();
// Çalışırken yüklenen fotoğraflar (wwwroot/uploads) için. MapStaticAssets yalnızca derleme anında var olan dosyaları sunar.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); // Kimsin?
app.UseAuthorization();  // Buna yetkin var mı?

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();