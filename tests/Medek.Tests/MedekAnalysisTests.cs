using Medek.Api.Data;
using Medek.Api.Models;
using Medek.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Medek.Tests;

public class MedekAnalysisTests
{
    private readonly MedekAnalysisService _service = new();

    [Fact]
    public void ValidateSoruKatkilari_SumMustEqual100()
    {
        Assert.True(MedekAnalysisService.ValidateSoruKatkilari([100m]).IsValid);
        Assert.True(MedekAnalysisService.ValidateSoruKatkilari([60m, 40m]).IsValid);
        Assert.False(MedekAnalysisService.ValidateSoruKatkilari([60m, 30m]).IsValid);
        Assert.False(MedekAnalysisService.ValidateSoruKatkilari([60m, 50m]).IsValid);
        Assert.False(MedekAnalysisService.ValidateSoruKatkilari([]).IsValid);
        Assert.False(MedekAnalysisService.ValidateSoruKatkilari([0m, 100m]).IsValid);
    }

    [Fact]
    public void ValidateOgrenciPuani_AllowsNullAndZero_RejectsOverflowAndNegative()
    {
        Assert.True(MedekAnalysisService.ValidateOgrenciPuani(null, 20m).IsValid);
        Assert.True(MedekAnalysisService.ValidateOgrenciPuani(0m, 20m).IsValid);
        Assert.True(MedekAnalysisService.ValidateOgrenciPuani(20m, 20m).IsValid);
        Assert.False(MedekAnalysisService.ValidateOgrenciPuani(20.5m, 20m).IsValid);
        Assert.False(MedekAnalysisService.ValidateOgrenciPuani(-1m, 20m).IsValid);
    }

    [Fact]
    public void CalculateReport_DistinguishesNullFromZero()
    {
        var ders = new Ders { Id = 1, Kod = "BLP101", Ad = "Test", Program = new AkademikProgram { ProgramAdi = "BP", BolumAdi = "BT" } };
        var doc1 = new DersOgrenmeCiktisi { Id = 1, DersId = 1, Kod = "DÖÇ1", Sira = 1, Aciklama = "Test" };
        var ogrenciler = new List<Ogrenci>
        {
            new() { Id = 1, DersId = 1, OgrenciNo = "1", AdSoyad = "A" },
            new() { Id = 2, DersId = 1, OgrenciNo = "2", AdSoyad = "B" },
            new() { Id = 3, DersId = 1, OgrenciNo = "3", AdSoyad = "C" }
        };
        var soru = new Soru
        {
            Id = 1,
            SoruNo = 1,
            MaksimumPuan = 10m,
            SoruCiktiIliskileri = [new SoruCiktiIliskisi { SoruId = 1, DocId = 1, KatkiYuzdesi = 100m }],
            OgrenciCevaplari =
            [
                new OgrenciCevabi { OgrenciId = 1, SoruId = 1, AlinanPuan = 10m, DegerlendirmeDurumu = "Degerlendirildi" },
                new OgrenciCevabi { OgrenciId = 2, SoruId = 1, AlinanPuan = 0m, DegerlendirmeDurumu = "Degerlendirildi" },
                new OgrenciCevabi { OgrenciId = 3, SoruId = 1, AlinanPuan = null, DegerlendirmeDurumu = "Girilmedi" }
            ]
        };

        var report = _service.CalculateReport(ders, null, [doc1], [], [], [soru], ogrenciler);
        var q = report.SoruAnalizleri.Single();

        // 2 değerlendirilen öğrenci (10 ve 0), 1 boş -> ortalama = 5.00, başarı = %50.00
        Assert.Equal(2, q.DegerlendirilenOgrenciSayisi);
        Assert.Equal(1, q.BosBirakilanSayisi);
        Assert.Equal(5.00m, q.OrtalamaPuan);
        Assert.Equal(50.00m, q.BasariYuzdesi);
        Assert.Equal(50.00m, report.DocAnalizleri.Single().KazanimYuzdesi);
    }

    [Fact]
    public void CalculateReport_UnmeasuredDocShowsNotMeasured_AndExcludedFromPcDenominator()
    {
        var ders = new Ders { Id = 1, Kod = "BLP101", Ad = "Test", Program = new AkademikProgram { ProgramAdi = "BP", BolumAdi = "BT" } };
        var doc1 = new DersOgrenmeCiktisi { Id = 1, DersId = 1, Kod = "DÖÇ1", Sira = 1, Aciklama = "Ölçülen" };
        var doc2 = new DersOgrenmeCiktisi { Id = 2, DersId = 1, Kod = "DÖÇ2", Sira = 2, Aciklama = "Ölçülmeyen" };
        var pc1 = new ProgramCiktisi { Id = 1, Kod = "PÇ1", Sira = 1, Aciklama = "PC1" };
        var pc2 = new ProgramCiktisi { Id = 2, Kod = "PÇ2", Sira = 2, Aciklama = "PC2" };

        var iliskiler = new List<CiktiIliskisi>
        {
            new() { DocId = 1, PcId = 1, IliskiAgirligi = 2 },
            new() { DocId = 2, PcId = 1, IliskiAgirligi = 3 }, // DÖÇ2 ölçülmediği için PÇ1 paydasına girmemeli!
            new() { DocId = 2, PcId = 2, IliskiAgirligi = 3 }  // PÇ2 hiç ölçülmemiş olmalı
        };

        var ogrenci = new Ogrenci { Id = 1, DersId = 1, OgrenciNo = "1", AdSoyad = "A" };
        var soru = new Soru
        {
            Id = 1,
            SoruNo = 1,
            MaksimumPuan = 10m,
            SoruCiktiIliskileri = [new SoruCiktiIliskisi { SoruId = 1, DocId = 1, KatkiYuzdesi = 100m }],
            OgrenciCevaplari = [new OgrenciCevabi { OgrenciId = 1, SoruId = 1, AlinanPuan = 8m }]
        };

        var report = _service.CalculateReport(ders, null, [doc1, doc2], [pc1, pc2], iliskiler, [soru], [ogrenci]);

        var d2 = report.DocAnalizleri.Single(d => d.Kod == "DÖÇ2");
        Assert.False(d2.Olculdu);
        Assert.Null(d2.KazanimYuzdesi);
        Assert.Equal("olculmedi", d2.DurumSeviyesi);

        var p1 = report.PcAnalizleri.Single(p => p.Kod == "PÇ1");
        Assert.True(p1.Olculdu);
        Assert.Equal(80.00m, p1.KatkiYuzdesi); // (80 * 2) / 2 = 80
        Assert.Equal(2, p1.ToplamIliskiAgirligi);

        var p2 = report.PcAnalizleri.Single(p => p.Kod == "PÇ2");
        Assert.False(p2.Olculdu);
        Assert.Null(p2.KatkiYuzdesi);
    }

    [Fact]
    public async Task SeededVizeData_MatchesReportHandCalculatedValues()
    {
        var options = new DbContextOptionsBuilder<MedekDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new MedekDbContext(options);
        await DbSeeder.SeedAsync(db, new SeedOptions("Test-parolasi-1", "Test-parolasi-2"));

        var vize = await db.Sinavlar.FirstAsync(s => s.Tur == "Vize");
        var report = await _service.GetExamAnalysisAsync(db, vize.Id);

        Assert.NotNull(report);
        Assert.Equal(5, report!.SoruAnalizleri.Count);

        // Soru 1: (8+5+10+6+9)/5 = 7.6 / 10 = %76
        Assert.Equal(7.60m, report.SoruAnalizleri[0].OrtalamaPuan);
        Assert.Equal(76.00m, report.SoruAnalizleri[0].BasariYuzdesi);

        // Soru 3: (15+12+18+10+16)/5 = 14.2 / 20 = %71
        Assert.Equal(14.20m, report.SoruAnalizleri[2].OrtalamaPuan);
        Assert.Equal(71.00m, report.SoruAnalizleri[2].BasariYuzdesi);

        // DÖÇ2: Soru 2 (100% -> 58/75) + Soru 3 (60% -> 42.6/60) = 100.6 / 135 = %74.52
        var doc2 = report.DocAnalizleri.Single(d => d.Kod == "DÖÇ2");
        Assert.Equal(74.52m, doc2.KazanimYuzdesi);

        // DÖÇ3: Soru 3 (40% -> 28.4/40) = %71.00
        var doc3 = report.DocAnalizleri.Single(d => d.Kod == "DÖÇ3");
        Assert.Equal(71.00m, doc3.KazanimYuzdesi);

        // Öncelik sırası 1. sırada en düşük kazanımlı DÖÇ3 olmalı
        Assert.Equal("DÖÇ3", report.OncelikliIyilestirmeListesi.First().Kod);

        // PÇ5 yalnızca DÖÇ5 ile ilişkili (ağırlık 1) -> DÖÇ5 = %78.00 olduğundan PÇ5 = %78.00
        var pc5 = report.PcAnalizleri.Single(p => p.Kod == "PÇ5");
        Assert.Equal(78.00m, pc5.KatkiYuzdesi);
    }
}
