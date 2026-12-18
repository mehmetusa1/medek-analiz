using System.Security.Claims;
using Medek.Api.Data;
using Medek.Api.Dtos;
using Medek.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    public const string StampClaim = "medek:stamp";

    private readonly MedekDbContext _db;
    private readonly LoginHints _hints;

    public AuthController(MedekDbContext db, LoginHints hints)
    {
        _db = db;
        _hints = hints;
    }

    /// <summary>Giriş ekranı deneme hesaplarını gösterebilir mi? Yalnızca yerel LocalDB kurulumunda.</summary>
    [HttpGet("hints")]
    public ActionResult<object> Hints() => Ok(new { demoHesaplar = _hints.ShowDemoAccounts });

    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<ActionResult<UserDto>> Login([FromBody] LoginRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Eposta) || string.IsNullOrWhiteSpace(req.Parola))
            return BadRequest(new { message = "E-posta ve parola zorunludur." });

        var email = req.Eposta.Trim().ToLowerInvariant();
        var user = await _db.Kullanicilar.FirstOrDefaultAsync(k => k.Eposta.ToLower() == email);
        if (user is null || !PasswordService.VerifyPassword(req.Parola, user.ParolaOzeti))
            return Unauthorized(new { message = "E-posta veya parola hatalı." });

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.AdSoyad),
            new(ClaimTypes.Email, user.Eposta),
            new(ClaimTypes.Role, user.Rol),
            new(StampClaim, PasswordPolicy.Stamp(user.ParolaOzeti))
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });

        return Ok(new UserDto(user.Id, user.AdSoyad, user.Eposta, user.Rol));
    }

    /// <summary>Oturum açmış kullanıcı kendi parolasını değiştirir; diğer cihazlardaki oturumlar kapanır.</summary>
    [Authorize]
    [EnableRateLimiting("login")]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        var userId = CourseAccessService.UserId(User);
        var user = userId is null ? null : await _db.Kullanicilar.FindAsync(userId.Value);
        if (user is null) return Unauthorized();

        if (string.IsNullOrEmpty(req.MevcutParola) || !PasswordService.VerifyPassword(req.MevcutParola, user.ParolaOzeti))
            return BadRequest(new { message = "Mevcut parola hatalı." });
        var pwError = PasswordPolicy.Validate(req.YeniParola);
        if (pwError is not null) return BadRequest(new { message = pwError });
        if (req.YeniParola == req.MevcutParola)
            return BadRequest(new { message = "Yeni parola mevcut parolayla aynı olamaz." });

        user.ParolaOzeti = PasswordService.HashPassword(req.YeniParola);
        await _db.SaveChangesAsync();

        // Bu cihazın oturumunu yeni damgayla yenile; diğer cihazlar bir sonraki istekte düşer.
        var claims = User.Claims.Where(c => c.Type != StampClaim).ToList();
        claims.Add(new Claim(StampClaim, PasswordPolicy.Stamp(user.ParolaOzeti)));
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) });
        return Ok(new { ok = true });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { ok = true });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idStr, out var userId))
            return Unauthorized();

        var user = await _db.Kullanicilar.FindAsync(userId);
        if (user is null) return Unauthorized();

        return Ok(new UserDto(user.Id, user.AdSoyad, user.Eposta, user.Rol));
    }
}
