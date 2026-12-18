namespace Medek.Api.Services;

/// <summary>Parola kuralı tek yerde: en az 10 karakter (sunucuda Seed parolalarıyla aynı kural).</summary>
public static class PasswordPolicy
{
    public const int MinLength = 10;
    public const int MaxLength = 128;

    /// <summary>Geçerliyse null, değilse kullanıcıya gösterilecek hata iletisi.</summary>
    public static string? Validate(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < MinLength)
            return $"Parola en az {MinLength} karakter olmalıdır.";
        if (password.Length > MaxLength)
            return $"Parola en fazla {MaxLength} karakter olabilir.";
        if (string.IsNullOrWhiteSpace(password))
            return "Parola yalnızca boşluktan oluşamaz.";
        return null;
    }

    /// <summary>Parola değişince eski çerezleri geçersiz kılmak için özetten türetilen damga (şema değişikliği gerektirmez).</summary>
    public static string Stamp(string passwordHash) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(passwordHash)))[..16];
}
