using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Medek.Api.Data;

/// <summary>
/// Yalnızca "dotnet ef migrations ..." komutları için. Migration'lar PostgreSQL içindir;
/// uygulamayı (ve veritabanı bağlantısını) başlatmadan modeli okur. Gerçek bağlantı dizesi burada yoktur.
/// Yeni migration: dotnet tool run dotnet-ef migrations add <Ad> --project src/Medek.Api
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MedekDbContext>
{
    public MedekDbContext CreateDbContext(string[] args)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        var options = new DbContextOptionsBuilder<MedekDbContext>()
            .UseNpgsql("Host=localhost;Database=medek_tasarim;Username=tasarim;Password=tasarim")
            .Options;
        return new MedekDbContext(options);
    }
}
