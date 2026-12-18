using System.Text.Json;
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
public class AnalysisController : ControllerBase
{
    private readonly MedekDbContext _db;
    private readonly MedekAnalysisService _analysis;
    private readonly ExportService _export;
    private readonly CourseAccessService _access;

    public AnalysisController(MedekDbContext db, MedekAnalysisService analysis, ExportService export, CourseAccessService access)
    {
        _db = db;
        _analysis = analysis;
        _export = export;
        _access = access;
    }

    [HttpGet("exams/{examId:int}/analysis")]
    public async Task<ActionResult<ExamAnalysisReportDto>> GetExamAnalysis(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var report = await _analysis.GetExamAnalysisAsync(_db, examId);
        if (report is null) return NotFound();
        return Ok(report);
    }

    [HttpGet("courses/{courseId:int}/comparison")]
    public async Task<ActionResult<CourseComparisonDto>> GetCourseComparison(int courseId)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var comparison = await _analysis.GetCourseComparisonAsync(_db, courseId);
        if (comparison is null) return NotFound();
        return Ok(comparison);
    }

    [HttpPost("exams/{examId:int}/analysis/snapshot")]
    public async Task<IActionResult> SaveSnapshot(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var report = await _analysis.GetExamAnalysisAsync(_db, examId);
        if (report is null) return NotFound();

        var snap = new AnalizSonucu
        {
            DersId = report.DersId,
            SinavId = examId,
            AnalizDonemi = $"{report.AkademikYil} {report.Donem}",
            HesaplamaSurumu = "v1.0",
            RaporJson = JsonSerializer.Serialize(report),
            OlusturmaTarihi = DateTime.UtcNow
        };
        _db.AnalizSonuclari.Add(snap);
        await _db.SaveChangesAsync();
        return Ok(new { snap.Id, snap.OlusturmaTarihi });
    }

    [HttpGet("exams/{examId:int}/export/excel")]
    public async Task<IActionResult> ExportExcel(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var report = await _analysis.GetExamAnalysisAsync(_db, examId);
        if (report is null) return NotFound();

        var bytes = _export.GenerateAnalysisExcel(report);
        var filename = $"MEDEK_Analiz_{report.DersKod}_{report.SinavTuru}_{DateTime.Now:yyyyMMdd}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", filename);
    }

    [HttpGet("exams/{examId:int}/export/pdf")]
    public async Task<IActionResult> ExportPdf(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var report = await _analysis.GetExamAnalysisAsync(_db, examId);
        if (report is null) return NotFound();

        var bytes = _export.GenerateAnalysisPdf(report);
        var filename = $"MEDEK_Analiz_{report.DersKod}_{report.SinavTuru}_{DateTime.Now:yyyyMMdd}.pdf";
        return File(bytes, "application/pdf", filename);
    }

    // --- PUKÖ İYİLEŞTİRME FAALİYETLERİ ---
    [HttpGet("courses/{courseId:int}/improvements")]
    public async Task<ActionResult<List<ImprovementDto>>> GetImprovements(int courseId)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var list = await _db.IyilestirmeFaaliyetleri
            .Include(i => i.Doc)
            .Where(i => i.DersId == courseId)
            .OrderByDescending(i => i.OlusturmaTarihi)
            .Select(i => new ImprovementDto(
                i.Id, i.DersId, i.DocId, i.Doc.Kod, i.IliskiliKonu, i.FaaliyetAciklamasi,
                i.OneriKaynagi, i.SorumluKisi, i.HedefTarih, i.Durum,
                i.OncekiKazanimYuzdesi, i.SonrakiKazanimYuzdesi, i.IzlemeNotu, i.OlusturmaTarihi))
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("courses/{courseId:int}/improvements")]
    public async Task<ActionResult<ImprovementDto>> CreateImprovement(int courseId, [FromBody] UpsertImprovementRequest req)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var doc = await _db.DersOgrenmeCiktilari.FirstOrDefaultAsync(d => d.Id == req.DocId && d.DersId == courseId);
        if (doc is null) return BadRequest(new { message = "Geçerli bir DÖÇ seçilmelidir." });

        var entity = new IyilestirmeFaaliyeti
        {
            DersId = courseId,
            DocId = req.DocId,
            IliskiliKonu = string.IsNullOrWhiteSpace(req.IliskiliKonu) ? doc.IliskiliKonu : req.IliskiliKonu.Trim(),
            FaaliyetAciklamasi = req.FaaliyetAciklamasi.Trim(),
            OneriKaynagi = string.IsNullOrWhiteSpace(req.OneriKaynagi) ? "Manuel" : req.OneriKaynagi.Trim(),
            SorumluKisi = req.SorumluKisi?.Trim() ?? "",
            HedefTarih = req.HedefTarih,
            Durum = string.IsNullOrWhiteSpace(req.Durum) ? "Planlandı" : req.Durum.Trim(),
            OncekiKazanimYuzdesi = req.OncekiKazanimYuzdesi,
            SonrakiKazanimYuzdesi = req.SonrakiKazanimYuzdesi,
            IzlemeNotu = req.IzlemeNotu?.Trim() ?? ""
        };
        _db.IyilestirmeFaaliyetleri.Add(entity);
        await _db.SaveChangesAsync();

        return Ok(new ImprovementDto(
            entity.Id, entity.DersId, entity.DocId, doc.Kod, entity.IliskiliKonu, entity.FaaliyetAciklamasi,
            entity.OneriKaynagi, entity.SorumluKisi, entity.HedefTarih, entity.Durum,
            entity.OncekiKazanimYuzdesi, entity.SonrakiKazanimYuzdesi, entity.IzlemeNotu, entity.OlusturmaTarihi));
    }

    [HttpPut("improvements/{id:int}")]
    public async Task<ActionResult<ImprovementDto>> UpdateImprovement(int id, [FromBody] UpsertImprovementRequest req)
    {
        if (!await _access.CanAccessImprovementAsync(User, id)) return NotFound();
        var entity = await _db.IyilestirmeFaaliyetleri.Include(i => i.Doc).FirstOrDefaultAsync(i => i.Id == id);
        if (entity is null) return NotFound();

        entity.IliskiliKonu = req.IliskiliKonu?.Trim() ?? entity.IliskiliKonu;
        entity.FaaliyetAciklamasi = req.FaaliyetAciklamasi.Trim();
        entity.SorumluKisi = req.SorumluKisi?.Trim() ?? "";
        entity.HedefTarih = req.HedefTarih;
        entity.Durum = req.Durum.Trim();
        entity.OncekiKazanimYuzdesi = req.OncekiKazanimYuzdesi;
        entity.SonrakiKazanimYuzdesi = req.SonrakiKazanimYuzdesi;
        entity.IzlemeNotu = req.IzlemeNotu?.Trim() ?? "";

        await _db.SaveChangesAsync();
        return Ok(new ImprovementDto(
            entity.Id, entity.DersId, entity.DocId, entity.Doc.Kod, entity.IliskiliKonu, entity.FaaliyetAciklamasi,
            entity.OneriKaynagi, entity.SorumluKisi, entity.HedefTarih, entity.Durum,
            entity.OncekiKazanimYuzdesi, entity.SonrakiKazanimYuzdesi, entity.IzlemeNotu, entity.OlusturmaTarihi));
    }

    [HttpDelete("improvements/{id:int}")]
    public async Task<IActionResult> DeleteImprovement(int id)
    {
        if (!await _access.CanAccessImprovementAsync(User, id)) return NotFound();
        var entity = await _db.IyilestirmeFaaliyetleri.FindAsync(id);
        if (entity is null) return NotFound();
        _db.IyilestirmeFaaliyetleri.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPost("exams/{examId:int}/improvements/auto-suggest")]
    public async Task<ActionResult<List<ImprovementDto>>> AutoSuggestImprovements(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var report = await _analysis.GetExamAnalysisAsync(_db, examId);
        if (report is null) return NotFound();

        var existingOpenDocIds = await _db.IyilestirmeFaaliyetleri
            .Where(i => i.DersId == report.DersId && i.Durum == "Planlandı")
            .Select(i => i.DocId)
            .ToListAsync();

        var created = new List<IyilestirmeFaaliyeti>();
        // Hedefin altında kalan veya en düşük 2 DÖÇ için kural tabanlı öneri oluştur
        var candidates = report.OncelikliIyilestirmeListesi
            .Where(d => d.HedefinAltinda && !existingOpenDocIds.Contains(d.DocId))
            .ToList();

        if (candidates.Count == 0)
        {
            candidates = report.OncelikliIyilestirmeListesi
                .Where(d => !existingOpenDocIds.Contains(d.DocId))
                .Take(2)
                .ToList();
        }

        foreach (var d in candidates)
        {
            var item = new IyilestirmeFaaliyeti
            {
                DersId = report.DersId,
                DocId = d.DocId,
                IliskiliKonu = string.IsNullOrWhiteSpace(d.IliskiliKonu) ? d.Kod : d.IliskiliKonu,
                FaaliyetAciklamasi = d.OnerilenFaaliyet,
                OneriKaynagi = "KuralTabanli",
                SorumluKisi = report.OgretimElemani,
                HedefTarih = DateTime.Today.AddDays(21),
                Durum = "Planlandı",
                OncekiKazanimYuzdesi = d.KazanimYuzdesi,
                IzlemeNotu = $"{report.SinavAd} analizinden otomatik oluşturuldu."
            };
            _db.IyilestirmeFaaliyetleri.Add(item);
            created.Add(item);
        }

        await _db.SaveChangesAsync();
        return await GetImprovements(report.DersId);
    }
}
