using Medek.Api.Data;
using Medek.Api.Dtos;
using Medek.Api.Models;
using Medek.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Controllers;

/// <summary>Kullanıcı yönetimi: yalnızca yönetici.</summary>
[ApiController]
[Authorize(Roles = CourseAccessService.AdminRole)]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private static readonly string[] Roles = [CourseAccessService.AdminRole, "OgretimElemani"];
    private readonly MedekDbContext _db;

    public UsersController(MedekDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<UserListItemDto>>> List()
    {
        var users = await _db.Kullanicilar
            .OrderBy(k => k.AdSoyad)
            .Select(k => new UserListItemDto(k.Id, k.AdSoyad, k.Eposta, k.Rol, k.Dersler.Count, k.OlusturmaTarihi))
            .ToListAsync();
        return Ok(users);
    }

    [HttpPost]
    public async Task<ActionResult<UserListItemDto>> Create([FromBody] CreateUserRequest req)
    {
        var ad = req.AdSoyad?.Trim() ?? "";
        var email = req.Eposta?.Trim().ToLowerInvariant() ?? "";
        if (ad.Length is 0 or > 120) return BadRequest(new { message = "Ad soyad zorunludur (en fazla 120 karakter)." });
        if (email.Length > 160 || !System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            return BadRequest(new { message = "Geçerli bir e-posta adresi girin." });
        if (!Roles.Contains(req.Rol)) return BadRequest(new { message = "Rol Yonetici ya da OgretimElemani olmalıdır." });
        var pwError = PasswordPolicy.Validate(req.Parola);
        if (pwError is not null) return BadRequest(new { message = pwError });
        if (await _db.Kullanicilar.AnyAsync(k => k.Eposta.ToLower() == email))
            return Conflict(new { message = "Bu e-posta ile kayıtlı bir kullanıcı var." });

        var user = new Kullanici { AdSoyad = ad, Eposta = email, Rol = req.Rol, ParolaOzeti = PasswordService.HashPassword(req.Parola) };
        _db.Kullanicilar.Add(user);
        await _db.SaveChangesAsync();
        return Ok(new UserListItemDto(user.Id, user.AdSoyad, user.Eposta, user.Rol, 0, user.OlusturmaTarihi));
    }

    [HttpPost("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest req)
    {
        var pwError = PasswordPolicy.Validate(req.YeniParola);
        if (pwError is not null) return BadRequest(new { message = pwError });
        var user = await _db.Kullanicilar.FindAsync(id);
        if (user is null) return NotFound();
        user.ParolaOzeti = PasswordService.HashPassword(req.YeniParola); // eski çerezler damga değişince düşer
        await _db.SaveChangesAsync();
        return Ok(new { ok = true });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (CourseAccessService.UserId(User) == id)
            return BadRequest(new { message = "Kendi hesabınızı silemezsiniz." });
        var user = await _db.Kullanicilar.FindAsync(id);
        if (user is null) return NotFound();
        if (user.Rol == CourseAccessService.AdminRole &&
            await _db.Kullanicilar.CountAsync(k => k.Rol == CourseAccessService.AdminRole) <= 1)
            return BadRequest(new { message = "Son yönetici silinemez." });

        _db.Kullanicilar.Remove(user); // dersleri "Atanmadı" olur (FK SetNull); veri silinmez
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
