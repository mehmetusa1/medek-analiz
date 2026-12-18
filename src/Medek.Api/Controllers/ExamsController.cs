using ClosedXML.Excel;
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
public class ExamsController : ControllerBase
{
    private readonly MedekDbContext _db;
    private readonly ExportService _exportService;
    private readonly CourseAccessService _access;

    public ExamsController(MedekDbContext db, ExportService exportService, CourseAccessService access)
    {
        _db = db;
        _exportService = exportService;
        _access = access;
    }

    // --- SINAVLAR ---
    [HttpGet("courses/{courseId:int}/exams")]
    public async Task<ActionResult<List<ExamSummaryDto>>> GetExams(int courseId)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var list = await _db.Sinavlar
            .Where(s => s.DersId == courseId)
            .Include(s => s.Sorular)
            .OrderBy(s => s.Tarih).ThenBy(s => s.Id)
            .Select(s => new ExamSummaryDto(
                s.Id, s.DersId, s.Ad, s.Tur, s.Tarih, s.AkademikYil, s.Donem, s.ToplamPuan, s.Sorular.Count))
            .ToListAsync();
        return Ok(list);
    }

    [HttpGet("exams/{examId:int}")]
    public async Task<ActionResult<ExamDetailDto>> GetExam(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var exam = await _db.Sinavlar
            .Include(s => s.Sorular).ThenInclude(q => q.SoruCiktiIliskileri)
            .FirstOrDefaultAsync(s => s.Id == examId);
        if (exam is null) return NotFound();

        return Ok(ToExamDetail(exam));
    }

    [HttpPost("courses/{courseId:int}/exams")]
    public async Task<ActionResult<ExamDetailDto>> CreateExam(int courseId, [FromBody] CreateExamRequest req)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var ders = await _db.Dersler.FindAsync(courseId);
        if (ders is null) return NotFound(new { message = "Ders bulunamadı." });

        var validationError = ValidateQuestions(req.Sorular)
            ?? await ValidateDocsBelongToCourseAsync(courseId, req.Sorular);
        if (validationError is not null)
            return BadRequest(new { message = validationError });

        var exam = new Sinav
        {
            DersId = courseId,
            Ad = req.Ad.Trim(),
            Tur = string.IsNullOrWhiteSpace(req.Tur) ? "Vize" : req.Tur.Trim(),
            Tarih = req.Tarih == default ? DateTime.Today : req.Tarih,
            AkademikYil = string.IsNullOrWhiteSpace(req.AkademikYil) ? ders.AkademikYil : req.AkademikYil.Trim(),
            Donem = string.IsNullOrWhiteSpace(req.Donem) ? ders.Donem : req.Donem.Trim(),
            ToplamPuan = req.Sorular.Sum(q => q.MaksimumPuan)
        };

        foreach (var q in req.Sorular.OrderBy(x => x.SoruNo))
        {
            var soru = new Soru
            {
                SoruNo = q.SoruNo,
                Baslik = q.Baslik?.Trim() ?? $"Soru {q.SoruNo}",
                MaksimumPuan = q.MaksimumPuan
            };
            foreach (var k in q.Katkilar)
            {
                soru.SoruCiktiIliskileri.Add(new SoruCiktiIliskisi
                {
                    DocId = k.DocId,
                    KatkiYuzdesi = k.KatkiYuzdesi
                });
            }
            exam.Sorular.Add(soru);
        }

        _db.Sinavlar.Add(exam);
        await _db.SaveChangesAsync();
        return Ok(ToExamDetail(exam));
    }

    [HttpPut("exams/{examId:int}")]
    public async Task<ActionResult<ExamDetailDto>> UpdateExam(int examId, [FromBody] CreateExamRequest req)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var exam = await _db.Sinavlar
            .Include(s => s.Sorular).ThenInclude(q => q.SoruCiktiIliskileri)
            .Include(s => s.Sorular).ThenInclude(q => q.OgrenciCevaplari)
            .FirstOrDefaultAsync(s => s.Id == examId);
        if (exam is null) return NotFound();

        var validationError = ValidateQuestions(req.Sorular)
            ?? await ValidateDocsBelongToCourseAsync(exam.DersId, req.Sorular);
        if (validationError is not null)
            return BadRequest(new { message = validationError });

        exam.Ad = req.Ad.Trim();
        exam.Tur = req.Tur.Trim();
        exam.Tarih = req.Tarih;
        exam.AkademikYil = req.AkademikYil.Trim();
        exam.Donem = req.Donem.Trim();
        exam.ToplamPuan = req.Sorular.Sum(q => q.MaksimumPuan);

        // Mevcut soruları SoruNo üzerinden güncelle, silinenleri kaldır, yenileri ekle
        var incomingByNo = req.Sorular.ToDictionary(q => q.SoruNo);
        var toRemove = exam.Sorular.Where(q => !incomingByNo.ContainsKey(q.SoruNo)).ToList();
        foreach (var rem in toRemove)
            _db.Sorular.Remove(rem);

        foreach (var input in req.Sorular.OrderBy(x => x.SoruNo))
        {
            var existing = exam.Sorular.FirstOrDefault(q => q.SoruNo == input.SoruNo);
            if (existing is null)
            {
                var yeni = new Soru
                {
                    SinavId = exam.Id,
                    SoruNo = input.SoruNo,
                    Baslik = input.Baslik?.Trim() ?? $"Soru {input.SoruNo}",
                    MaksimumPuan = input.MaksimumPuan
                };
                foreach (var k in input.Katkilar)
                    yeni.SoruCiktiIliskileri.Add(new SoruCiktiIliskisi { DocId = k.DocId, KatkiYuzdesi = k.KatkiYuzdesi });
                exam.Sorular.Add(yeni);
            }
            else
            {
                existing.Baslik = input.Baslik?.Trim() ?? existing.Baslik;
                existing.MaksimumPuan = input.MaksimumPuan;
                _db.SoruCiktiIliskileri.RemoveRange(existing.SoruCiktiIliskileri);
                existing.SoruCiktiIliskileri.Clear();
                foreach (var k in input.Katkilar)
                    existing.SoruCiktiIliskileri.Add(new SoruCiktiIliskisi { SoruId = existing.Id, DocId = k.DocId, KatkiYuzdesi = k.KatkiYuzdesi });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(ToExamDetail(exam));
    }

    [HttpDelete("exams/{examId:int}")]
    public async Task<IActionResult> DeleteExam(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var exam = await _db.Sinavlar.FindAsync(examId);
        if (exam is null) return NotFound();

        _db.AnalizSonuclari.RemoveRange(_db.AnalizSonuclari.Where(a => a.SinavId == examId));
        _db.Sinavlar.Remove(exam);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- ÖĞRENCİLER ---
    [HttpGet("courses/{courseId:int}/students")]
    public async Task<ActionResult<List<StudentDto>>> GetStudents(int courseId)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        var list = await _db.Ogrenciler
            .Where(o => o.DersId == courseId)
            .OrderBy(o => o.OgrenciNo)
            .Select(o => new StudentDto(o.Id, o.DersId, o.OgrenciNo, o.AdSoyad))
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost("courses/{courseId:int}/students")]
    public async Task<ActionResult<StudentDto>> CreateStudent(int courseId, [FromBody] CreateStudentRequest req)
    {
        if (!await _access.CanAccessCourseAsync(User, courseId)) return NotFound();
        if (string.IsNullOrWhiteSpace(req.OgrenciNo) || string.IsNullOrWhiteSpace(req.AdSoyad))
            return BadRequest(new { message = "Öğrenci numarası ve ad-soyad zorunludur." });

        var no = req.OgrenciNo.Trim();
        if (await _db.Ogrenciler.AnyAsync(o => o.DersId == courseId && o.OgrenciNo == no))
            return Conflict(new { message = $"'{no}' numaralı öğrenci bu derste zaten kayıtlı." });

        var entity = new Ogrenci { DersId = courseId, OgrenciNo = no, AdSoyad = req.AdSoyad.Trim() };
        _db.Ogrenciler.Add(entity);
        await _db.SaveChangesAsync();
        return Ok(new StudentDto(entity.Id, entity.DersId, entity.OgrenciNo, entity.AdSoyad));
    }

    [HttpDelete("students/{id:int}")]
    public async Task<IActionResult> DeleteStudent(int id)
    {
        if (!await _access.CanAccessStudentAsync(User, id)) return NotFound();
        var entity = await _db.Ogrenciler.FindAsync(id);
        if (entity is null) return NotFound();

        _db.OgrenciCevaplari.RemoveRange(_db.OgrenciCevaplari.Where(c => c.OgrenciId == id));
        _db.Ogrenciler.Remove(entity);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // --- PUAN GİRİŞİ ---
    [HttpGet("exams/{examId:int}/scores")]
    public async Task<ActionResult<ExamScoreGridDto>> GetScoreGrid(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var exam = await _db.Sinavlar
            .Include(s => s.Sorular).ThenInclude(q => q.SoruCiktiIliskileri)
            .Include(s => s.Sorular).ThenInclude(q => q.OgrenciCevaplari)
            .FirstOrDefaultAsync(s => s.Id == examId);
        if (exam is null) return NotFound();

        var ogrenciler = await _db.Ogrenciler
            .Where(o => o.DersId == exam.DersId)
            .OrderBy(o => o.OgrenciNo)
            .Select(o => new StudentDto(o.Id, o.DersId, o.OgrenciNo, o.AdSoyad))
            .ToListAsync();

        var sorular = exam.Sorular
            .OrderBy(q => q.SoruNo)
            .Select(q => new QuestionDto(
                q.Id, q.SoruNo, q.Baslik, q.MaksimumPuan,
                q.SoruCiktiIliskileri.Select(k => new QuestionDocInput(k.DocId, k.KatkiYuzdesi)).ToList()))
            .ToList();

        var puanlar = exam.Sorular
            .SelectMany(q => q.OgrenciCevaplari)
            .Select(c => new ScoreCellDto(c.OgrenciId, c.SoruId, c.AlinanPuan, c.DegerlendirmeDurumu))
            .ToList();

        return Ok(new ExamScoreGridDto(exam.Id, exam.Ad, ogrenciler, sorular, puanlar));
    }

    [HttpPut("exams/{examId:int}/scores")]
    public async Task<IActionResult> SaveScores(int examId, [FromBody] SaveScoresRequest req)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var exam = await _db.Sinavlar
            .Include(s => s.Sorular)
            .FirstOrDefaultAsync(s => s.Id == examId);
        if (exam is null) return NotFound();

        var questionMap = exam.Sorular.ToDictionary(q => q.Id);
        var courseStudentIds = (await _db.Ogrenciler
            .Where(o => o.DersId == exam.DersId).Select(o => o.Id).ToListAsync()).ToHashSet();
        foreach (var cell in req.Puanlar)
        {
            if (!questionMap.TryGetValue(cell.SoruId, out var soru))
                return BadRequest(new { message = $"Geçersiz soru kimliği: {cell.SoruId}" });
            if (!courseStudentIds.Contains(cell.OgrenciId))
                return BadRequest(new { message = $"Geçersiz öğrenci kimliği: {cell.OgrenciId}" });

            var (ok, err) = MedekAnalysisService.ValidateOgrenciPuani(cell.AlinanPuan, soru.MaksimumPuan);
            if (!ok) return BadRequest(new { message = $"Soru {soru.SoruNo}: {err}" });
        }

        var soruIds = questionMap.Keys.ToList();
        var existing = await _db.OgrenciCevaplari
            .Where(c => soruIds.Contains(c.SoruId))
            .ToListAsync();
        var existingMap = existing.ToDictionary(c => (c.OgrenciId, c.SoruId));

        foreach (var cell in req.Puanlar)
        {
            var durum = cell.AlinanPuan.HasValue ? "Degerlendirildi" : "Girilmedi";
            if (existingMap.TryGetValue((cell.OgrenciId, cell.SoruId), out var item))
            {
                item.AlinanPuan = cell.AlinanPuan;
                item.DegerlendirmeDurumu = durum;
            }
            else
            {
                _db.OgrenciCevaplari.Add(new OgrenciCevabi
                {
                    OgrenciId = cell.OgrenciId,
                    SoruId = cell.SoruId,
                    AlinanPuan = cell.AlinanPuan,
                    DegerlendirmeDurumu = durum
                });
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new { ok = true, saved = req.Puanlar.Count });
    }

    // --- EXCEL ŞABLON VE İÇE AKTARIM ---
    [HttpGet("exams/{examId:int}/scores/template")]
    public async Task<IActionResult> DownloadScoresTemplate(int examId)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        var exam = await _db.Sinavlar
            .Include(s => s.Sorular).ThenInclude(q => q.OgrenciCevaplari)
            .FirstOrDefaultAsync(s => s.Id == examId);
        if (exam is null) return NotFound();

        var ogrenciler = await _db.Ogrenciler.Where(o => o.DersId == exam.DersId).ToListAsync();
        var bytes = _exportService.GenerateScoresTemplate(exam, ogrenciler, exam.Sorular.ToList());
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"MEDEK_Puan_Sablon_{exam.Tur}_{exam.Id}.xlsx");
    }

    [HttpPost("exams/{examId:int}/scores/import")]
    public async Task<ActionResult<ExcelImportResultDto>> ImportScoresExcel(int examId, IFormFile file)
    {
        if (!await _access.CanAccessExamAsync(User, examId)) return NotFound();
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Lütfen bir Excel (.xlsx) dosyası seçin." });

        var exam = await _db.Sinavlar
            .Include(s => s.Sorular)
            .FirstOrDefaultAsync(s => s.Id == examId);
        if (exam is null) return NotFound();

        var orderedQuestions = exam.Sorular.OrderBy(q => q.SoruNo).ToList();
        var existingStudents = await _db.Ogrenciler.Where(o => o.DersId == exam.DersId).ToListAsync();
        var studentByNo = existingStudents.ToDictionary(o => o.OgrenciNo.Trim(), StringComparer.OrdinalIgnoreCase);

        var soruIds = orderedQuestions.Select(q => q.Id).ToList();
        var existingAnswers = await _db.OgrenciCevaplari.Where(c => soruIds.Contains(c.SoruId)).ToListAsync();
        var answerMap = existingAnswers.ToDictionary(c => (c.OgrenciId, c.SoruId));

        var uyarilar = new List<string>();
        int islenenHucre = 0;
        int eklenenOgrenci = 0;

        using var stream = file.OpenReadStream();
        using var wb = new XLWorkbook(stream);
        var ws = wb.Worksheet(1);
        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;

        for (int row = 2; row <= lastRow; row++)
        {
            var ogrNo = ws.Cell(row, 1).GetString().Trim();
            var adSoyad = ws.Cell(row, 2).GetString().Trim();
            if (string.IsNullOrWhiteSpace(ogrNo) && string.IsNullOrWhiteSpace(adSoyad))
                continue;

            if (string.IsNullOrWhiteSpace(ogrNo))
            {
                uyarilar.Add($"Satır {row}: Öğrenci numarası boş olduğu için atlandı.");
                continue;
            }

            if (!studentByNo.TryGetValue(ogrNo, out var ogrenci))
            {
                ogrenci = new Ogrenci
                {
                    DersId = exam.DersId,
                    OgrenciNo = ogrNo,
                    AdSoyad = string.IsNullOrWhiteSpace(adSoyad) ? $"Öğrenci {ogrNo}" : adSoyad
                };
                _db.Ogrenciler.Add(ogrenci);
                await _db.SaveChangesAsync();
                studentByNo[ogrNo] = ogrenci;
                eklenenOgrenci++;
            }

            for (int colIdx = 0; colIdx < orderedQuestions.Count; colIdx++)
            {
                var soru = orderedQuestions[colIdx];
                var cell = ws.Cell(row, 3 + colIdx);
                decimal? score = null;

                if (!cell.IsEmpty())
                {
                    var raw = cell.GetString().Trim().Replace(',', '.');
                    if (!string.IsNullOrWhiteSpace(raw))
                    {
                        if (!decimal.TryParse(raw, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
                        {
                            uyarilar.Add($"Satır {row}, S{soru.SoruNo}: '{raw}' geçerli bir sayı değil, atlandı.");
                            continue;
                        }

                        var (ok, err) = MedekAnalysisService.ValidateOgrenciPuani(parsed, soru.MaksimumPuan);
                        if (!ok)
                        {
                            uyarilar.Add($"Satır {row}, S{soru.SoruNo}: {err}");
                            continue;
                        }
                        score = parsed;
                    }
                }

                var durum = score.HasValue ? "Degerlendirildi" : "Girilmedi";
                if (answerMap.TryGetValue((ogrenci.Id, soru.Id), out var existingAns))
                {
                    existingAns.AlinanPuan = score;
                    existingAns.DegerlendirmeDurumu = durum;
                }
                else
                {
                    var yeni = new OgrenciCevabi
                    {
                        OgrenciId = ogrenci.Id,
                        SoruId = soru.Id,
                        AlinanPuan = score,
                        DegerlendirmeDurumu = durum
                    };
                    _db.OgrenciCevaplari.Add(yeni);
                    answerMap[(ogrenci.Id, soru.Id)] = yeni;
                }
                islenenHucre++;
            }
        }

        await _db.SaveChangesAsync();
        return Ok(new ExcelImportResultDto(islenenHucre, eklenenOgrenci, uyarilar));
    }

    private async Task<string?> ValidateDocsBelongToCourseAsync(int courseId, List<CreateQuestionInput> sorular)
    {
        var ids = sorular.SelectMany(q => q.Katkilar).Select(k => k.DocId).Distinct().ToList();
        if (ids.Count == 0) return null;
        var valid = await _db.DersOgrenmeCiktilari
            .Where(d => d.DersId == courseId && ids.Contains(d.Id))
            .Select(d => d.Id)
            .ToListAsync();
        return ids.Except(valid).Any()
            ? "Soru katkıları yalnızca bu dersin öğrenme çıktılarına bağlanabilir."
            : null;
    }

    private static string? ValidateQuestions(List<CreateQuestionInput> sorular)
    {
        if (sorular is null || sorular.Count == 0)
            return "Sınavda en az bir soru tanımlanmalıdır.";

        if (sorular.GroupBy(q => q.SoruNo).Any(g => g.Count() > 1))
            return "Aynı soru numarası birden fazla kez kullanılmış.";

        foreach (var q in sorular)
        {
            if (q.Baslik is { Length: > 200 })
                return $"Soru {q.SoruNo} konusu en fazla 200 karakter olabilir.";
            if (q.MaksimumPuan <= 0)
                return $"Soru {q.SoruNo} için maksimum puan 0'dan büyük olmalıdır.";

            var (ok, err) = MedekAnalysisService.ValidateSoruKatkilari(q.Katkilar.Select(k => k.KatkiYuzdesi));
            if (!ok) return $"Soru {q.SoruNo}: {err}";
        }
        return null;
    }

    private static ExamDetailDto ToExamDetail(Sinav exam) => new(
        exam.Id,
        exam.DersId,
        exam.Ad,
        exam.Tur,
        exam.Tarih,
        exam.AkademikYil,
        exam.Donem,
        exam.ToplamPuan,
        exam.Sorular
            .OrderBy(q => q.SoruNo)
            .Select(q => new QuestionDto(
                q.Id, q.SoruNo, q.Baslik, q.MaksimumPuan,
                q.SoruCiktiIliskileri.Select(k => new QuestionDocInput(k.DocId, k.KatkiYuzdesi)).ToList()))
            .ToList());
}
