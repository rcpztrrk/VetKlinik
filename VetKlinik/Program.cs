using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Servisler;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;   // e-posta onayi yok

        // admin sifresi "sau" oldugu icin sifre kurallarini gevsettim
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()   // rol bazli yetkilendirme icin
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

// randevu kuralları tek yerde, her istekte yeni bir nesne (DbContext ile aynı ömür)
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IHayvanServisi, HayvanServisi>();

// MCP istemcileri çerez yerine token ile giriş yapıyor
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme, o => o.BearerTokenExpiration = TimeSpan.FromHours(8));

// MCP sunucusu: araçlar Mcp/KlinikAraclari.cs içinde
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<KlinikAraclari>();

var app = builder.Build();

// Uygulama acilirken veritabanini guncelle, rolleri ve admin hesabini olustur
await VeriTohumlayici.BaslatAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Türkçe kültür ama ondalık ayırıcı nokta: formdaki "350.50" gibi değerler doğru okunsun
var kultur = new CultureInfo("tr-TR");
kultur.NumberFormat.NumberDecimalSeparator = ".";
kultur.NumberFormat.NumberGroupSeparator = ",";
kultur.NumberFormat.CurrencyDecimalSeparator = ".";
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kultur),
    SupportedCultures = new[] { kultur },
    SupportedUICultures = new[] { kultur }
});

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: token'ı olmayan 401 alır
app.MapMcp("/mcp").RequireAuthorization(p => p
    .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
    .RequireAuthenticatedUser());

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
