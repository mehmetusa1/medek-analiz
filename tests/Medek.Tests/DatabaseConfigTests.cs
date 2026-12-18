using Medek.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Medek.Tests;

public class DatabaseConfigTests
{
    private static IConfiguration Config(params (string Key, string? Value)[] items) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(items.Select(i => new KeyValuePair<string, string?>(i.Key, i.Value)))
            .Build();

    [Fact]
    public void Varsayilan_LocalDb_SqlServerdir()
    {
        var cfg = Config(("ConnectionStrings:DefaultConnection", @"Server=(localdb)\MSSQLLocalDB;Database=X;Trusted_Connection=True"));
        Assert.Equal(DbProvider.SqlServer, DatabaseConfig.Detect(cfg));
    }

    [Theory]
    [InlineData("postgresql://u:p@host/db")]
    [InlineData("postgres://u:p@host/db")]
    [InlineData("Host=h;Database=d;Username=u;Password=p")]
    public void Postgres_baglanti_bicimi_otomatik_taninir(string conn)
    {
        var cfg = Config(("ConnectionStrings:DefaultConnection", conn));
        Assert.Equal(DbProvider.Postgres, DatabaseConfig.Detect(cfg));
    }

    [Fact]
    public void Acik_saglayici_ayari_onceliklidir()
    {
        var cfg = Config(("Database:Provider", "Postgres"), ("ConnectionStrings:DefaultConnection", "bos"));
        Assert.Equal(DbProvider.Postgres, DatabaseConfig.Detect(cfg));
    }

    [Fact]
    public void Uri_baglantisi_anahtar_deger_bicimine_cevrilir()
    {
        // Parolada özel karakterler (@, /, %) adreste kodlanmış gelir
        var sonuc = DatabaseConfig.ToNpgsqlConnectionString("postgresql://kullanici:p%40ss%2Fw%25@ep-abc.neon.tech/medek?sslmode=require&channel_binding=require");
        var b = new Npgsql.NpgsqlConnectionStringBuilder(sonuc);
        Assert.Equal("ep-abc.neon.tech", b.Host);
        Assert.Equal(5432, b.Port);
        Assert.Equal("medek", b.Database);
        Assert.Equal("kullanici", b.Username);
        Assert.Equal("p@ss/w%", b.Password);
        Assert.Equal(Npgsql.SslMode.Require, b.SslMode);
    }

    [Fact]
    public void Uzak_sunucuda_ssl_varsayilan_olarak_zorunludur()
    {
        var b = new Npgsql.NpgsqlConnectionStringBuilder(DatabaseConfig.ToNpgsqlConnectionString("postgresql://u:p@db.example.com/x"));
        Assert.Equal(Npgsql.SslMode.Require, b.SslMode);
    }

    [Fact]
    public void Anahtar_deger_baglantisi_degismez()
    {
        const string s = "Host=h;Database=d;Username=u;Password=p";
        Assert.Equal(s, DatabaseConfig.ToNpgsqlConnectionString(s));
    }

    [Fact]
    public void Postgres_semasi_uretilir_ve_tarihler_saat_dilimsizdir()
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        var opts = new DbContextOptionsBuilder<MedekDbContext>()
            .UseNpgsql("Host=localhost;Database=x;Username=x;Password=x").Options;
        using var db = new MedekDbContext(opts);

        var sql = db.Database.GenerateCreateScript();

        Assert.Contains("timestamp without time zone", sql);
        Assert.DoesNotContain("timestamp with time zone", sql);
        Assert.DoesNotContain("datetime2", sql);
        Assert.Contains("\"Kullanicilar\"", sql);
    }
}

public class MigrationTests
{
    [Fact]
    public void Model_degisti_ama_migration_eklenmediyse_uyarir()
    {
        // Entities.cs / MedekDbContext değişince şu komut çalıştırılmalı:
        //   dotnet tool run dotnet-ef migrations add <Ad> --project src/Medek.Api
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        var opts = new DbContextOptionsBuilder<MedekDbContext>()
            .UseNpgsql("Host=localhost;Database=x;Username=x;Password=x").Options;
        using var db = new MedekDbContext(opts);

        Assert.NotEmpty(db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges(),
            "Model, son migration'dan farklı. Yeni bir migration ekleyin (README: 'Veritabanı değişikliği').");
    }
}
