using System.Security.Claims;
using Medek.Api.Data;
using Medek.Api.Dtos;
using Medek.Api.Models;
using Medek.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class CoursesController : ControllerBase
{
    private readonly MedekDbContext _db;
    private readonly CourseAccessService _access;

    public CoursesController(MedekDbContext db, CourseAccessService access)
    {
        _db = db;
        _access = access;
    }

    // --- PROGRAMLAR ---
    [HttpGet("programs")]
    public async Task<ActionResult<List<ProgramDto>>> GetPrograms()
    {
        var list = await _db.Programlar
            .OrderBy(p => p.ProgramAdi)
            .Select(p => new ProgramDto(p.Id, p.Kod, p.ProgramAdi, p.BolumAdi))
            .ToListAsync();
        return Ok(list);
    }

    [Authorize(Roles = CourseAccessService.AdminRole)]
    [HttpPost("programs")]
    public async Task<ActionResult<ProgramDto>> CreateProgram([FromBody] CreateProgramRequest req)
    {
        var entity = new AkademikProgram
        {
            Kod = req.Kod.Trim().ToUpperInvariant(),
            ProgramAdi = req.ProgramAdi.Trim(),
            BolumAdi = req.BolumAdi.Trim()
        };
        _db.Programlar.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new ProgramDto(entity.Id, entity.Kod, entity.ProgramAdi, entity.BolumAdi));
    }

    // --- PROGRAM ÇIKTILARI (PÇ) ---
    [HttpGet("programs/{programId:int}/pcs")]
    public async Task<ActionResult<List<ProgramCiktisiDto>>> GetPcs(int programId)
    {
        var list = await _db.ProgramCiktilari
            .Where(p => p.ProgramId == programId)
            .OrderBy(p => p.Sira).ThenBy(p => p.Kod)
            .Select(p => new ProgramCiktisiDto(p.Id, p.ProgramId, p.Kod, p.Aciklama, p.Sira))
            .ToListAsync();
        return Ok(list);
    }

    [Authorize(Roles = CourseAccessService.AdminRole)]
    [HttpPost("programs/{programId:int}/pcs")]
    public async Task<ActionResult<ProgramCiktisiDto>> CreatePc(int programId, [FromBody] UpsertProgramCiktisiRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Kod) || string.IsNullOrWhiteSpace(req.Aciklama))
            return BadRequest(new { message = "PÇ kodu ve açıklaması zorunludur." });

        var kod = req.Kod.Trim().ToUpperInvariant();
        if (await _db.ProgramCiktilari.AnyAsync(p => p.ProgramId == programId && p.Kod == kod))
            return Conflict(new { message = $"'{kod}' kodu bu programda zaten tanımlı." });

        var nextOrder = req.Sira > 0 ? req.Sira : (await _db.ProgramCiktilari.CountAsync(p => p.ProgramId == programId) + 1);
        var entity = new ProgramCiktisi
        {
            ProgramId = programId,
            Kod = kod,
            Aciklama = req.Aciklama.Trim(),
            Sira = nextOrder
        };
        _db.ProgramCiktilari.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new ProgramCiktisiDto(entity.Id, entity.ProgramId, entity.Kod, entity.Aciklama, entity.Sira));
    }

    [Authorize(Roles = CourseAccessService.AdminRole)]
    [HttpPut("pcs/{id:int}")]
    public async Task<ActionResult<ProgramCiktisiDto>> UpdatePc(int id, [FromBody] UpsertProgramCiktisiRequest req)
    {
        var entity = await _db.ProgramCiktilari.FindAsync(id);
        if (entity is null) return NotFound();

        entity.Kod = req.Kod.Trim().ToUpperInvariant();
        entity.Aciklama = req.Aciklama.Trim();
        if (req.Sira > 0) entity.Sira = req.Sira;
        await _db.SaveChangesAsync();
        return Ok(new ProgramCiktisiDto(entity.Id, entity.ProgramId, entity.Kod, entity.Aciklama, entity.Sira));
    }

    [Authorize(Roles = CourseAccessService.AdminRole)]
    [HttpDelete("pcs/{id:int}")]
    public async Task<IActionResult> DeletePc(int id)
    {
        var entity = await _db.ProgramCiktilari.FindAsync(id);
        if (entity is null) return NotFound();

        var links = await _db.CiktiIliskileri.Where(c => c.PcId == id).ToListAsync();
        _db.CiktiIliskileri.RemoveRange(links);
        _db.ProgramCiktilari.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- DERSLER ---
    [HttpGet("courses")]
    public async Task<ActionResult<List<CourseSummaryDto>>> GetCourses()
    {
        var list = await _access.VisibleCourses(User)
            .Include(d => d.Program)
            .Include(d => d.OgretimElemani)
            .Include(d => d.DersOgrenmeCiktilari)
            .Include(d => d.Sinavlar)
            .Include(d => d.Ogrenciler)
            .OrderByDescending(d => d.Id)
            .ToListAsync();

        var result = list.Select(d => new CourseSummaryDto(
            d.Id,
            d.ProgramId,
            d.Program.ProgramAdi,
            d.Program.BolumAdi,
            d.Kod,
            d.Ad,
            d.AkademikYil,
            d.Donem,
            d.Kredi,
            d.Akts,
            d.OgretimElemani?.AdSoyad ?? "Atanmadı",
            new ThresholdsDto(d.EsikCokIyi, d.EsikYeterli, d.EsikGelistirilmeli),
            d.DersOgrenmeCiktilari.Count,
            d.Sinavlar.Count,
            d.Ogrenciler.Count,
            d.OgretimElemaniId)).ToList();

        return Ok(result);
    }

    [HttpPost("courses")]
    public async Task<ActionResult<CourseSummaryDto>> CreateCourse([FromBody] CreateCourseRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Kod) || string.IsNullOrWhiteSpace(req.Ad))
            return BadRequest(new { message = "Ders kodu ve adı zorunludur." });

        var program = await _db.Programlar.FindAsync(req.ProgramId);
        if (program is null) return BadRequest(new { message = "Geçerli bir program seçilmelidir." });

        int? userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null;
        var entity = new Ders
        {
            ProgramId = req.ProgramId,
            OgretimElemaniId = userId,
            Kod = req.Kod.Trim().ToUpperInvariant(),
            Ad = req.Ad.Trim(),
            AkademikYil = string.IsNullOrWhiteSpace(req.AkademikYil) ? "2026-2027" : req.AkademikYil.Trim(),
            Donem = string.IsNullOrWhiteSpace(req.Donem) ? "Güz" : req.Donem.Trim(),
            Kredi = Math.Max(1, req.Kredi),
            Akts = Math.Max(1, req.Akts)
        };
        _db.Dersler.Add(entity);
        await _db.SaveChangesAsync();

        var user = userId.HasValue ? await _db.Kullanicilar.FindAsync(userId.Value) : null;
        return Ok(new CourseSummaryDto(
            entity.Id, entity.ProgramId, program.ProgramAdi, program.BolumAdi,
            entity.Kod, entity.Ad, entity.AkademikYil, entity.Donem, entity.Kredi, entity.Akts,
            user?.AdSoyad ?? "Atanmadı",
            new ThresholdsDto(entity.EsikCokIyi, entity.EsikYeterli, entity.EsikGelistirilmeli),
            0, 0, 0, userId));
    }

    [HttpPut("courses/{id:int}/thresholds")]
    public async Task<ActionResult<ThresholdsDto>> UpdateThresholds(int id, [FromBody] UpdateThresholdsRequest req)
    {
        if (!await _access.CanAccessCourseAsync(User, id)) return NotFound();
        if (!(req.CokIyi > req.Yeterli && req.Yeterli > req.Gelistirilmeli && req.Gelistirilmeli > 0 && req.CokIyi <= 100))
            return BadRequest(new { message = "Eşikler geçerli sırayla olmalıdır: 100 >= Çok İyi > Yeterli > Geliştirilmeli > 0." });

        var ders = await _db.Dersler.FindAsync(id);
        if (ders is null) return NotFound();

        ders.EsikCokIyi = req.CokIyi;
        ders.EsikYeterli = req.Yeterli;
        ders.EsikGelistirilmeli = req.Gelistirilmeli;
        await _db.SaveChangesAsync();

        return Ok(new ThresholdsDto(ders.EsikCokIyi, ders.EsikYeterli, ders.EsikGelistirilmeli));
    }

    /// <summary>Dersi bir öğretim elemanına atar (null = atamayı kaldır). Yalnızca yönetici.</summary>
    [Authorize(Roles = CourseAccessService.AdminRole)]
    [HttpPut("courses/{id:int}/instructor")]
    public async Task<IActionResult> AssignInstructor(int id, [FromBody] AssignInstructorRequest req)
    {
        var ders = await _db.Dersler.FindAsync(id);
        if (ders is null) return NotFound();
        if (req.KullaniciId is not null && !await _db.Kullanicilar.AnyAsync(k => k.Id == req.KullaniciId))
            return BadRequest(new { message = "Geçerli bir kullanıcı seçin." });
        ders.OgretimElemaniId = req.KullaniciId;
        await _db.SaveChangesAsync();
        return Ok(new { ok = true });
    }

    [HttpDelete("courses/{id:int}")]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        if (!await _access.CanAccessCourseAsync(User, id)) return NotFound();
        var ders = await _db.Dersler
            .Include(d => d.Ogrenciler)
            .Include(d => d.Sinavlar).ThenInclude(s => s.Sorular)
            .Include(d => d.DersOgrenmeCiktilari)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (ders is null) return NotFound();

        var soruIds = ders.Sinavlar.SelectMany(s => s.Sorular).Select(q => q.Id).ToList();
        var docIds = ders.DersOgrenmeCiktilari.Select(x => x.Id).ToList();

        _db.OgrenciCevaplari.RemoveRange(_db.OgrenciCevaplari.Where(c => soruIds.Contains(c.SoruId)));
        _db.SoruCiktiIliskileri.RemoveRange(_db.SoruCiktiIliskileri.Where(sc => soruIds.Contains(sc.SoruId)));
        _db.CiktiIliskileri.RemoveRange(_db.CiktiIliskileri.Where(ci => docIds.Contains(ci.DocId)));
        _db.AnalizSonuclari.RemoveRange(_db.AnalizSonuclari.Where(a => a.DersId == id));
        _db.IyilestirmeFaaliyetleri.RemoveRange(_db.IyilestirmeFaaliyetleri.Where(i => i.DersId == id));
        _db.Sinavlar.RemoveRange(ders.Sinavlar);
        _db.Ogrenciler.RemoveRange(ders.Ogrenciler);
        _db.DersOgrenmeCiktilari.RemoveRange(ders.DersOgrenmeCiktilari);
        _db.Dersler.Remove(ders);

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- DERS ÖĞRENME ÇIKTILARI (DÖÇ) ---
    [HttpGet("courses/{courseId:int}/docs")]
    public async Task<ActionResult<List<DocDto>>> GetDocs(int courseId)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var list = await _db.DersOgrenmeCiktilari
            .Where(d => d.DersId == courseId)
            .OrderBy(d => d.Sira).ThenBy(d => d.Kod)
            .Select(d => new DocDto(d.Id, d.DersId, d.Kod, d.Aciklama, d.IliskiliKonu, d.HedefKazanimYuzdesi, d.Sira))
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("courses/{courseId:int}/docs")]
    public async Task<ActionResult<DocDto>> CreateDoc(int courseId, [FromBody] UpsertDocRequest req)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        if (string.IsNullOrWhiteSpace(req.Kod) || string.IsNullOrWhiteSpace(req.Aciklama))
            return BadRequest(new { message = "DÖÇ kodu ve açıklaması zorunludur." });

        var kod = req.Kod.Trim().ToUpperInvariant();
        if (await _db.DersOgrenmeCiktilari.AnyAsync(d => d.DersId == courseId && d.Kod == kod))
            return Conflict(new { message = $"'{kod}' kodu bu derste zaten tanımlı." });

        var nextOrder = req.Sira > 0 ? req.Sira : (await _db.DersOgrenmeCiktilari.CountAsync(d => d.DersId == courseId) + 1);
        var entity = new DersOgrenmeCiktisi
        {
            DersId = courseId,
            Kod = kod,
            Aciklama = req.Aciklama.Trim(),
            IliskiliKonu = req.IliskiliKonu?.Trim() ?? "",
            HedefKazanimYuzdesi = req.HedefKazanimYuzdesi > 0 ? req.HedefKazanimYuzdesi : 70m,
            Sira = nextOrder
        };
        _db.DersOgrenmeCiktilari.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new DocDto(entity.Id, entity.DersId, entity.Kod, entity.Aciklama, entity.IliskiliKonu, entity.HedefKazanimYuzdesi, entity.Sira));
    }

    [HttpPut("docs/{id:int}")]
    public async Task<ActionResult<DocDto>> UpdateDoc(int id, [FromBody] UpsertDocRequest req)
    {
        if (!await _access.CanAccessDocAsync(User, id)) return NotFound();
        var entity = await _db.DersOgrenmeCiktilari.FindAsync(id);
        if (entity is null) return NotFound();

        entity.Kod = req.Kod.Trim().ToUpperInvariant();
        entity.Aciklama = req.Aciklama.Trim();
        entity.IliskiliKonu = req.IliskiliKonu?.Trim() ?? "";
        if (req.HedefKazanimYuzdesi > 0) entity.HedefKazanimYuzdesi = req.HedefKazanimYuzdesi;
        if (req.Sira > 0) entity.Sira = req.Sira;

        await _db.SaveChangesAsync();
        return Ok(new DocDto(entity.Id, entity.DersId, entity.Kod, entity.Aciklama, entity.IliskiliKonu, entity.HedefKazanimYuzdesi, entity.Sira));
    }

    [HttpDelete("docs/{id:int}")]
    public async Task<IActionResult> DeleteDoc(int id)
    {
        if (!await _access.CanAccessDocAsync(User, id)) return NotFound();
        var entity = await _db.DersOgrenmeCiktilari.FindAsync(id);
        if (entity is null) return NotFound();

        _db.SoruCiktiIliskileri.RemoveRange(_db.SoruCiktiIliskileri.Where(sc => sc.DocId == id));
        _db.CiktiIliskileri.RemoveRange(_db.CiktiIliskileri.Where(ci => ci.DocId == id));
        _db.IyilestirmeFaaliyetleri.RemoveRange(_db.IyilestirmeFaaliyetleri.Where(i => i.DocId == id));
        _db.DersOgrenmeCiktilari.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- DÖÇ–PÇ MATRİSİ ---
    [HttpGet("courses/{courseId:int}/matrix")]
    public async Task<ActionResult<MatrixResponseDto>> GetMatrix(int courseId)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var ders = await _db.Dersler.FindAsync(courseId);
        if (ders is null) return NotFound();

        var docler = await _db.DersOgrenmeCiktilari
            .Where(d => d.DersId == courseId)
            .OrderBy(d => d.Sira).ThenBy(d => d.Kod)
            .Select(d => new DocDto(d.Id, d.DersId, d.Kod, d.Aciklama, d.IliskiliKonu, d.HedefKazanimYuzdesi, d.Sira))
            .ToListAsync();

        var pcler = await _db.ProgramCiktilari
            .Where(p => p.ProgramId == ders.ProgramId)
            .OrderBy(p => p.Sira).ThenBy(p => p.Kod)
            .Select(p => new ProgramCiktisiDto(p.Id, p.ProgramId, p.Kod, p.Aciklama, p.Sira))
            .ToListAsync();

        var docIds = docler.Select(d => d.Id).ToList();
        var hucreler = await _db.CiktiIliskileri
            .Where(c => docIds.Contains(c.DocId))
            .Select(c => new MatrixCellDto(c.DocId, c.PcId, c.IliskiAgirligi))
            .ToListAsync();

        return Ok(new MatrixResponseDto(courseId, docler, pcler, hucreler));
    }

    [HttpPut("courses/{courseId:int}/matrix")]
    public async Task<IActionResult> SaveMatrix(int courseId, [FromBody] SaveMatrixRequest req)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        if (req.Hucreler.Any(h => h.IliskiAgirligi < 0 || h.IliskiAgirligi > 3))
            return BadRequest(new { message = "İlişki ağırlıkları 0 ile 3 arasında olmalıdır." });

        var docIds = await _db.DersOgrenmeCiktilari
            .Where(d => d.DersId == courseId)
            .Select(d => d.Id)
            .ToListAsync();

        var programId = await _db.Dersler.Where(d => d.Id == courseId).Select(d => d.ProgramId).FirstOrDefaultAsync();
        var pcIds = await _db.ProgramCiktilari.Where(p => p.ProgramId == programId).Select(p => p.Id).ToListAsync();

        var existing = await _db.CiktiIliskileri
            .Where(c => docIds.Contains(c.DocId))
            .ToListAsync();

        var existingMap = existing.ToDictionary(x => (x.DocId, x.PcId));
        foreach (var cell in req.Hucreler)
        {
            if (!docIds.Contains(cell.DocId) || !pcIds.Contains(cell.PcId)) continue;

            if (existingMap.TryGetValue((cell.DocId, cell.PcId), out var item))
            {
                item.IliskiAgirligi = cell.IliskiAgirligi;
            }
            else
            {
                _db.CiktiIliskileri.Add(new CiktiIliskisi
                {
                    DocId = cell.DocId,
                    PcId = cell.PcId,
                    IliskiAgirligi = cell.IliskiAgirligi
                });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new { ok = true });
    }
}
