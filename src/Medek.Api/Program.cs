using Medek.Api.Data;
using Medek.Api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Npgsql 6+: DateTime değerlerini Kind'a bakmadan "timestamp without time zone" olarak yazsın
// (SQL Server'daki datetime2 davranışıyla aynı; sunucu saat dilimi kayması olmaz).
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var dbProvider = DatabaseConfig.Detect(builder.Configuration);
var rawConnection = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection tanımlı değil.");

builder.Services.AddDbContext<MedekDbContext>(options =>
{
    if (dbProvider == DbProvider.Postgres)
        options.UseNpgsql(DatabaseConfig.ToNpgsqlConnectionString(rawConnection));
    else
        options.UseSqlServer(rawConnection);
});

builder.Services.AddScoped<MedekAnalysisService>();
builder.Services.AddScoped<ExportService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Medek.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// İlk çalıştırmada veritabanını ve 13 tabloyu oluştur, örnek verileri yükle.
// Not: EnsureCreated var olan bir şemayı güncellemez; ileride tablo değişirse EF migration gerekir.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MedekDbContext>();
    try
    {
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
    }
    catch (Exception ex) when (ex is System.Data.Common.DbException or InvalidOperationException or TimeoutException)
    {
        var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var ipucu = dbProvider == DbProvider.SqlServer
            ? "LocalDB kapalı olabilir; şu komutla başlatın: sqllocaldb start MSSQLLocalDB (BASLAT.bat bunu kendiliğinden yapar)."
            : "Sunucu adresini, kullanıcı/parolayı ve SSL ayarını kontrol edin (ConnectionStrings__DefaultConnection).";
        // Bağlantı dizesi parola içerebilir; günlüğe yazılmaz.
        log.LogCritical(ex, "Veritabanına bağlanılamadı ({Saglayici}). {Ipucu}", dbProvider, ipucu);
        Environment.Exit(1);
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
