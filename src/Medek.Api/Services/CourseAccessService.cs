using System.Security.Claims;
using Medek.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Services;

/// <summary>
/// Kim hangi derse dokunabilir? Kural: Yönetici her dersi görür; Öğretim Elemanı yalnızca
/// kendisine atanmış (Ders.OgretimElemaniId) derslerin sınav, öğrenci, puan, DÖÇ ve iyileştirme verisine erişir.
/// Erişimi olmayan kayıtlar için denetleyiciler 404 döner (kaydın var olup olmadığı sızdırılmaz).
/// </summary>
public class CourseAccessService
{
    public const string AdminRole = "Yonetici";

    private readonly MedekDbContext _db;

    public CourseAccessService(MedekDbContext db) => _db = db;

    public static int? UserId(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static bool IsAdmin(ClaimsPrincipal user) => user.IsInRole(AdminRole);

    /// <summary>Verilen sorgudaki dersleri kullanıcının görebileceklerle sınırlar.</summary>
    public IQueryable<Models.Ders> VisibleCourses(ClaimsPrincipal user)
    {
        if (IsAdmin(user)) return _db.Dersler;
        var uid = UserId(user);
        return _db.Dersler.Where(d => uid != null && d.OgretimElemaniId == uid);
    }

    public async Task<bool> CanAccessCourseAsync(ClaimsPrincipal user, int courseId)
    {
        if (IsAdmin(user)) return true;
        return await VisibleCourses(user).AnyAsync(d => d.Id == courseId);
    }

    public async Task<bool> CanAccessExamAsync(ClaimsPrincipal user, int examId)
    {
        if (IsAdmin(user)) return true;
        var courseIds = VisibleCourses(user).Select(d => d.Id);
        return await _db.Sinavlar.AnyAsync(s => s.Id == examId && courseIds.Contains(s.DersId));
    }

    public async Task<bool> CanAccessDocAsync(ClaimsPrincipal user, int docId)
    {
        if (IsAdmin(user)) return true;
        var courseIds = VisibleCourses(user).Select(d => d.Id);
        return await _db.DersOgrenmeCiktilari.AnyAsync(d => d.Id == docId && courseIds.Contains(d.DersId));
    }

    public async Task<bool> CanAccessStudentAsync(ClaimsPrincipal user, int studentId)
    {
        if (IsAdmin(user)) return true;
        var courseIds = VisibleCourses(user).Select(d => d.Id);
        return await _db.Ogrenciler.AnyAsync(o => o.Id == studentId && courseIds.Contains(o.DersId));
    }

    public async Task<bool> CanAccessImprovementAsync(ClaimsPrincipal user, int improvementId)
    {
        if (IsAdmin(user)) return true;
        var courseIds = VisibleCourses(user).Select(d => d.Id);
        return await _db.IyilestirmeFaaliyetleri.AnyAsync(i => i.Id == improvementId && courseIds.Contains(i.DersId));
    }
}
