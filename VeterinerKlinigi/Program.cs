using System.Globalization;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.AspNetCore;
using VeterinerKlinigi.Asistan;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Helpers;
using VeterinerKlinigi.Mcp;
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
    // 10. gün: Identity hata mesajları Türkçe ("... adresiyle zaten bir hesap var.")
    .AddErrorDescriber<TurkceIdentityHatalari>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // 9. gün: istek "Authorization: Bearer ..." başlığıyla geldiyse (MCP istemcisi, curl) çerez yerine
    // Bearer anahtarına bakılır. Tarayıcı bu başlığı göndermez, site eskisi gibi çerezle çalışır.
    options.ForwardDefaultSelector = context =>
        context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? IdentityConstants.BearerScheme
            : null;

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

// 9. gün: Bearer anahtarı (token) ile giriş. Anahtarı /api/hesap/token verir, süresi 1 saat.
// Anahtar uygulamanın kendi şifreleme anahtarıyla (Data Protection) imzalanır; depoya gizli bir şey yazılmaz.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// Servis katmanı: iş kuralları burada. MVC, REST API ve MCP aynı servisleri kullanır.
// Scoped = her HTTP isteği için bir örnek (DbContext ile aynı ömür).
builder.Services.AddScoped<IKlinikService, KlinikService>();
builder.Services.AddScoped<IHizmetService, HizmetService>();
builder.Services.AddScoped<IUzmanlikService, UzmanlikService>();
builder.Services.AddScoped<IVeterinerService, VeterinerService>();
builder.Services.AddScoped<IFotografService, FotografService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();

// 10. gün: site içi yapay zekâ asistanı (Gemini). Ayarlar appsettings.json'daki "Gemini" bölümünden,
// API anahtarı ise user-secrets'tan okunur (depoya girmez).
// AddHttpClient: AsistanService'e hazır bir HttpClient verilir (Gemini'ye istek atmak için).
builder.Services.Configure<GeminiAyarlari>(builder.Configuration.GetSection("Gemini"));
builder.Services.AddHttpClient<IAsistanService, AsistanService>(http => http.Timeout = TimeSpan.FromSeconds(60));

builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        // Enum'lar JSON'da sayı değil metin: "durum": "Bekliyor" (0 değil)
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        // Türkçe harfler olduğu gibi yazılsın: "Kısırlaştırma" ("Kısırla..." değil)
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
    });

// 9. gün: MCP sunucusu. Yapay zekâ asistanları /mcp adresine bağlanıp KlinikAraclari'ndaki araçları çağırır.
// AddAuthorizationFilters: araçlardaki [Authorize] / [Authorize(Roles = ...)] etiketleri çalışsın.
// Yetkisi olmayan kullanıcı o aracı listede hiç görmez, çağırırsa hata alır.
// McpJsonUtilities.DefaultOptions: SDK'nın kendi ayarları (camelCase vb.), üstüne iki ayar ekliyoruz.
var mcpJson = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions)
{
    Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) // Türkçe harfler olduğu gibi
};
mcpJson.Converters.Add(new JsonStringEnumConverter());     // "Bekliyor" (0 değil)

builder.Services.AddMcpServer()
    // Oturumlu mod: MCP Inspector önce "initialize" ile bağlanır, sonra aynı oturumda araçları ister.
    // Varsayılan (oturumsuz) modda Inspector'ın güncel sürümü araç listesini boş gösteriyor.
    .WithHttpTransport(o => o.SessionMode = HttpServerSessionMode.StatefulForInitializeClients)
    .AddAuthorizationFilters()
    .WithTools<KlinikAraclari>(mcpJson);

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

// 10. gün: 404 gibi gövdesi boş hata yanıtlarında Türkçe hata sayfası (HomeController.Durum).
// /api ve /mcp hariç: onlar JSON konuşur, HTML sayfa dönmemeli.
app.UseWhen(
    istek => !istek.Request.Path.StartsWithSegments("/api") && !istek.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));

app.UseHttpsRedirection();
// Çalışırken yüklenen fotoğraflar (wwwroot/uploads) için. MapStaticAssets yalnızca derleme anında var olan dosyaları sunar.
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); // Kimsin?
app.UseAuthorization();  // Buna yetkin var mı?

app.MapStaticAssets();

// 9. gün: MCP adresi → http://localhost:5172/mcp
app.MapMcp("/mcp");

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();