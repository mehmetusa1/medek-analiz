using Npgsql;

namespace Medek.Api.Data;

public enum DbProvider
{
    SqlServer,
    Postgres
}

/// <summary>
/// Hangi veritabanı sağlayıcısının kullanılacağını ve bağlantı dizesini belirler.
/// Yerel çalıştırma: SQL Server LocalDB (varsayılan). Sunucu: PostgreSQL.
/// Ortam değişkenleri: Database__Provider=Postgres, ConnectionStrings__DefaultConnection=...
/// </summary>
public static class DatabaseConfig
{
    public static DbProvider Detect(IConfiguration config)
    {
        var explicitProvider = config["Database:Provider"]?.Trim().ToLowerInvariant();
        if (explicitProvider is "postgres" or "postgresql" or "npgsql") return DbProvider.Postgres;
        if (explicitProvider is "sqlserver" or "mssql") return DbProvider.SqlServer;

        // Belirtilmemişse bağlantı dizesinin biçiminden anla
        var raw = config.GetConnectionString("DefaultConnection") ?? string.Empty;
        return LooksLikePostgres(raw) ? DbProvider.Postgres : DbProvider.SqlServer;
    }

    private static bool LooksLikePostgres(string raw) =>
        raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
        || raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
        || raw.Contains("Host=", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Neon/Render gibi servislerin verdiği "postgresql://kullanici:parola@sunucu/veritabani?sslmode=require"
    /// adresini Npgsql'in anladığı anahtar=değer biçimine çevirir. Zaten anahtar=değer ise olduğu gibi döner.
    /// </summary>
    public static string ToNpgsqlConnectionString(string raw)
    {
        if (!raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return raw;

        var uri = new Uri(raw);
        var userInfo = uri.UserInfo.Split(':', 2);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty
        };

        var isLocal = uri.Host is "localhost" or "127.0.0.1" or "::1";
        builder.SslMode = ParseSslMode(uri.Query) ?? (isLocal ? SslMode.Prefer : SslMode.Require);
        return builder.ConnectionString;
    }

    private static SslMode? ParseSslMode(string query)
    {
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2 && kv[0].Equals("sslmode", StringComparison.OrdinalIgnoreCase))
            {
                return kv[1].ToLowerInvariant() switch
                {
                    "disable" => SslMode.Disable,
                    "allow" => SslMode.Allow,
                    "prefer" => SslMode.Prefer,
                    "require" => SslMode.Require,
                    "verify-ca" => SslMode.VerifyCA,
                    "verify-full" => SslMode.VerifyFull,
                    _ => null
                };
            }
        }
        return null;
    }
}
