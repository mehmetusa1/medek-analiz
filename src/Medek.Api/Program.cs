using System.Threading.RateLimiting;
using System.Security.Claims;
using Medek.Api.Controllers;
using Medek.Api.Data;
using Medek.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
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

// Örnek hesap parolaları: yerel LocalDB'de bilinen deneme parolası varsayılandır ve giriş ekranında gösterilir.
// Sunucuda (PostgreSQL) parolalar ortam değişkeninden gelmek zorundadır; hiçbir parola kodda tutulmaz.
const string LocalDemoPassword = "Medek2026!";
var adminPasswordSetting = builder.Configuration["Seed:AdminPassword"];
var teacherPasswordSetting = builder.Configuration["Seed:TeacherPassword"];
var useLocalDemoPasswords = dbProvider == DbProvider.SqlServer
    && string.IsNullOrWhiteSpace(adminPasswordSetting) && string.IsNullOrWhiteSpace(teacherPasswordSetting);
var seedOptions = useLocalDemoPasswords
    ? new SeedOptions(LocalDemoPassword, LocalDemoPassword)
    : new SeedOptions(adminPasswordSetting, teacherPasswordSetting);
builder.Services.AddSingleton(new LoginHints(useLocalDemoPasswords));

builder.Services.AddScoped<MedekAnalysisService>();
builder.Services.AddScoped<ExportService>();
builder.Services.AddScoped<CourseAccessService>();

// Sunucu HTTPS'i bir ara sunucu (Render vb.) sonlandırır; gerçek istemci adresi/protokolü başlıklardan okunur.
if (builder.Configuration.GetValue<bool>("Security:TrustForwardedHeaders"))
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "Medek.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Configuration.GetValue<bool>("Security:SecureCookies")
            ? CookieSecurePolicy.Always
            : CookieSecurePolicy.SameAsRequest;
        // Kullanıcı silindiyse, rolü değiştiyse ya da parolası değiştiyse eski çerez geçersiz sayılır.
        options.Events.OnValidatePrincipal = async ctx =>
        {
            var db = ctx.HttpContext.RequestServices.GetRequiredService<MedekDbContext>();
            var principal = ctx.Principal;
            var uid = principal is null ? null : CourseAccessService.UserId(principal);
            var current = uid is null ? null : await db.Kullanicilar.AsNoTracking()
                .Where(k => k.Id == uid).Select(k => new { k.Rol, k.ParolaOzeti }).FirstOrDefaultAsync();
            if (principal is null || current is null
                || principal.FindFirstValue(AuthController.StampClaim) != PasswordPolicy.Stamp(current.ParolaOzeti)
                || !principal.IsInRole(current.Rol))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = async ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            await ctx.Response.WriteAsync("{\"message\":\"Bu işlem için yönetici yetkisi gerekir.\"}");
        };
    });

builder.Services.AddAuthorization();

// Parola denemesini yavaşlat: aynı adresten dakikada en fazla 10 giriş denemesi
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("{\"message\":\"Çok fazla deneme yapıldı. Bir dakika sonra tekrar deneyin.\"}", ct);
    };
});

var app = builder.Build();

if (builder.Configuration.GetValue<bool>("Security:TrustForwardedHeaders"))
    app.UseForwardedHeaders();

// İlk çalıştırmada veritabanını oluştur ve örnek verileri yükle.
// PostgreSQL: projede migration varsa onlar uygulanır (şema güvenle güncellenir).
// SQL Server LocalDB (yerel geliştirme): EnsureCreated; var olan şemayı güncellemez, değişiklikte yerel veritabanı silinip yeniden kurulur.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MedekDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        if (dbProvider == DbProvider.Postgres && db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db, seedOptions);
    }
    catch (SeedConfigurationException ex)
    {
        log.LogCritical("{Mesaj}", ex.Message);
        Environment.Exit(1);
    }
    catch (Exception ex) when (ex is System.Data.Common.DbException or InvalidOperationException or TimeoutException)
    {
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

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
