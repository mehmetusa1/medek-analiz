using System.Security.Claims;
using Medek.Api.Controllers;
using Medek.Api.Data;
using Medek.Api.Dtos;
using Medek.Api.Models;
using Medek.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Medek.Tests;

public class ExamQuestionEntryTests : IDisposable
{
    private readonly MedekDbContext _db;
    private readonly ExamsController _ctl;

    public ExamQuestionEntryTests()
    {
        _db = new MedekDbContext(new DbContextOptionsBuilder<MedekDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        _db.Programlar.Add(new AkademikProgram { Id = 1, Kod = "P", ProgramAdi = "P", BolumAdi = "B" });
        _db.Dersler.Add(new Ders { Id = 1, ProgramId = 1, Kod = "D1", Ad = "Ders" });
        _db.DersOgrenmeCiktilari.Add(new DersOgrenmeCiktisi { Id = 1, DersId = 1, Kod = "DÖÇ1", Aciklama = "a" });
        _db.SaveChanges();
        _ctl = new ExamsController(_db, null!, new CourseAccessService(_db))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, "Yonetici")], "test"))
                }
            }
        };
    }

    public void Dispose() => _db.Dispose();

    private static CreateQuestionInput Q(int no, string baslik, decimal puan = 10) =>
        new(no, baslik, puan, [new QuestionDocInput(1, 100)]);

    private static CreateExamRequest Exam(params CreateQuestionInput[] q) =>
        new("Vize", "Vize", new DateTime(2026, 12, 1), "2026-2027", "Güz", q.ToList());

    [Fact]
    public async Task Soru_konusu_kaydedilir_ve_geri_okunur()
    {
        var r = await _ctl.CreateExam(1, Exam(Q(1, " SQL JOIN "), Q(2, "Normalizasyon", 20)));
        var dto = Assert.IsType<ExamDetailDto>(Assert.IsType<OkObjectResult>(r.Result).Value);
        Assert.Equal(["SQL JOIN", "Normalizasyon"], dto.Sorular.OrderBy(s => s.SoruNo).Select(s => s.Baslik));
        Assert.Equal(30, dto.ToplamPuan);
    }

    [Fact]
    public async Task Ayni_soru_numarasi_iki_kez_kullanilamaz()
    {
        var r = await _ctl.CreateExam(1, Exam(Q(1, "A"), Q(1, "B")));
        Assert.IsType<BadRequestObjectResult>(r.Result);
        Assert.Empty(_db.Sinavlar);
    }

    [Fact]
    public async Task Cok_uzun_konu_reddedilir()
    {
        var r = await _ctl.CreateExam(1, Exam(Q(1, new string('x', 201))));
        Assert.IsType<BadRequestObjectResult>(r.Result);
    }

    [Fact]
    public async Task Duzenlemede_kalan_sorunun_puanlari_korunur_silinen_sorununki_gider()
    {
        var created = Assert.IsType<ExamDetailDto>(Assert.IsType<OkObjectResult>(
            (await _ctl.CreateExam(1, Exam(Q(1, "A"), Q(2, "B")))).Result).Value);
        var q1 = created.Sorular.Single(s => s.SoruNo == 1).Id;
        var q2 = created.Sorular.Single(s => s.SoruNo == 2).Id;
        _db.Ogrenciler.Add(new Ogrenci { Id = 1, DersId = 1, OgrenciNo = "1", AdSoyad = "Ö" });
        _db.OgrenciCevaplari.AddRange(
            new OgrenciCevabi { OgrenciId = 1, SoruId = q1, AlinanPuan = 7, DegerlendirmeDurumu = "Degerlendirildi" },
            new OgrenciCevabi { OgrenciId = 1, SoruId = q2, AlinanPuan = 5, DegerlendirmeDurumu = "Degerlendirildi" });
        await _db.SaveChangesAsync();

        // 1. soruyu yeniden adlandır ve puanını değiştir, 2. soruyu kaldır, 3. soru ekle
        var r = await _ctl.UpdateExam(created.Id, Exam(Q(1, "A (düzeltildi)", 15), Q(3, "C")));
        Assert.IsType<OkObjectResult>(r.Result);

        var sorular = await _db.Sorular.AsNoTracking().Where(s => s.SinavId == created.Id).OrderBy(s => s.SoruNo).ToListAsync();
        Assert.Equal([1, 3], sorular.Select(s => s.SoruNo));
        Assert.Equal("A (düzeltildi)", sorular[0].Baslik);
        Assert.Equal(15, sorular[0].MaksimumPuan);
        var cevaplar = await _db.OgrenciCevaplari.AsNoTracking().ToListAsync();
        var kalan = Assert.Single(cevaplar);
        Assert.Equal(q1, kalan.SoruId);
        Assert.Equal(7, kalan.AlinanPuan);
    }
}
