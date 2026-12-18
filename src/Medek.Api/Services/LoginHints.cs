namespace Medek.Api.Services;

/// <summary>
/// Giriş ekranında deneme hesaplarının gösterilip gösterilmeyeceği.
/// Yalnızca yerel LocalDB kurulumunda (herkesin bildiği örnek parolalarla) true olur; sunucuda false.
/// </summary>
public sealed record LoginHints(bool ShowDemoAccounts);
