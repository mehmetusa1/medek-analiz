using Medek.Api.Data;
using Medek.Api.Dtos;
using Medek.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Services;

public class MedekAnalysisService
{
    public const string HesaplamaModeliNotuText =
        "Bu yazılımın ürettiği yüzdeler, tanımlanan ölçme modeli ve girilen veriler kapsamında hesaplanan göstergelerdir. " +
        "Program çıktısı değerleri yalnızca ilgili ders üzerinden desteklenme düzeyini gösterir. Akreditasyon değerlendirmesinde " +
        "ölçme aracının uygunluğu, diğer dersler ve iyileştirme kayıtlarıyla birlikte yorumlanmalıdır.";

    public static (bool IsValid, string? Error) ValidateSoruKatkilari(IEnumerable<decimal> katkiYuzdeleri)
    {
        var list = katkiYuzdeleri.ToList();
        if (list.Count == 0)
            return (false, "Her soru en az bir Ders Öğrenme Çıktısı (DÖÇ) ile eşleştirilmelidir.");

        if (list.Any(k => k <= 0m || k > 100m))
            return (false, "Her katkı yüzdesi 0'dan büyük ve en fazla %100 olmalıdır.");

        var toplam = list.Sum();
        if (Math.Abs(toplam - 100m) > 0.01m)
            return (false, $"Bir sorunun DÖÇ katkı yüzdelerinin toplamı tam %100 olmalıdır (mevcut toplam: %{toplam:0.##}).");

        return (true, null);
    }

    public static (bool IsValid, string? Error) ValidateOgrenciPuani(decimal? alinanPuan, decimal maksimumPuan)
    {
        if (!alinanPuan.HasValue)
            return (true, null); // Boş hücre = girilmedi

        if (alinanPuan.Value < 0m)
            return (false, "Alınan puan 0'dan küçük olamaz.");

        if (alinanPuan.Value > maksimumPuan)
            return (false, $"Alınan puan ({alinanPuan.Value:0.##}), sorunun maksimum puanını ({maksimumPuan:0.##}) aşamaz.");

        return (true, null);
    }

    public static (string Seviye, string Etiket) EvaluateThreshold(decimal? yuzde, ThresholdsDto esikler)
    {
        if (!yuzde.HasValue)
            return ("olculmedi", "Ölçülmedi / Veri yok");

        if (yuzde.Value >= esikler.CokIyi)
            return ("cok_iyi", "Çok iyi düzeyde");

        if (yuzde.Value >= esikler.Yeterli)
            return ("yeterli", "Yeterli düzeyde");

        if (yuzde.Value >= esikler.Gelistirilmeli)
            return ("gelistirilmeli", "Geliştirilmesi gereken düzey");

        return ("kritik", "Kritik düzeyde");
    }

    public static string GenerateRuleBasedRecommendation(string konu, string aciklama, decimal? kazanimYuzdesi, decimal hedef, bool olculdu)
    {
        if (!olculdu || !kazanimYuzdesi.HasValue)
            return "Ölçme eksikliği: Bu öğrenme çıktısı için sınav sorusu eşleştirilmeli ve ölçme aracı tanımlanmalıdır.";

        if (kazanimYuzdesi.Value >= hedef)
            return "Kazanım hedefi karşılandı; mevcut uygulama ve ölçme yöntemi korunarak iyi örnek olarak belgelenebilir.";

        var combined = $"{konu} {aciklama}".ToLowerInvariant();
        var siddet = kazanimYuzdesi.Value < 50m ? "Öncelikli kritik müdahale: " : "İyileştirme önerisi: ";

        if (combined.Contains("algoritma") || combined.Contains("akış"))
            return siddet + "Problem çözme etkinlikleri, adım adım akış şeması atölyeleri ve akran değerlendirmesi planlanmalıdır.";

        if (combined.Contains("komut") || combined.Contains("programlama dil"))
            return siddet + "Ek laboratuvar uygulamaları, örnek kod çözümlemeleri ve haftalık kısa kodlama alıştırmaları eklenmelidir.";

        if (combined.Contains("bağlantı") || combined.Contains("sql") || combined.Contains("veritabanı"))
            return siddet + "Uygulamalı tekrar oturumu, bağlantı/sorgu hatalarını ayıklama etkinliği ve rehberli mini proje yaptırılmalıdır.";

        if (combined.Contains("kavram") || combined.Contains("temel"))
            return siddet + "Kavram haritaları, görsel özet notlar ve ders içi kısa pekiştirme quizleri uygulanmalıdır.";

        return siddet + $"'{(string.IsNullOrWhiteSpace(konu) ? "İlgili konu" : konu)}' kapsamında uygulamalı ek çalışma, örnek soru çözümü ve telafi etkinliği planlanmalıdır.";
    }

    public ExamAnalysisReportDto CalculateReport(
        Ders ders,
        Sinav? sinav,
        IReadOnlyCollection<DersOgrenmeCiktisi> docler,
        IReadOnlyCollection<ProgramCiktisi> pcler,
        IReadOnlyCollection<CiktiIliskisi> docPcIliskileri,
        IReadOnlyCollection<Soru> sorular,
        IReadOnlyCollection<Ogrenci> ogrenciler)
    {
        var esikler = new ThresholdsDto(ders.EsikCokIyi, ders.EsikYeterli, ders.EsikGelistirilmeli);
        var toplamOgrenci = ogrenciler.Count;

        // 1. Soru bazlı analiz
        var soruListesi = new List<QuestionAnalysisDto>();
        var evaluatedStudentIds = new HashSet<int>();

        foreach (var soru in sorular.OrderBy(s => s.SoruNo))
        {
            var cevaplar = soru.OgrenciCevaplari.ToList();
            var degerlendirilen = cevaplar.Where(c => c.AlinanPuan.HasValue).ToList();
            foreach (var c in degerlendirilen)
                evaluatedStudentIds.Add(c.OgrenciId);

            var degerlendirilenSayi = degerlendirilen.Count;
            var bosSayisi = Math.Max(0, toplamOgrenci - degerlendirilenSayi);

            decimal? ortalama = null;
            decimal? basariYuzdesi = null;
            bool olculdu = degerlendirilenSayi > 0 && soru.MaksimumPuan > 0m;

            if (olculdu)
            {
                ortalama = Math.Round(degerlendirilen.Sum(c => c.AlinanPuan!.Value) / degerlendirilenSayi, 2);
                basariYuzdesi = Math.Round((ortalama.Value / soru.MaksimumPuan) * 100m, 2);
            }

            var docKatkilari = soru.SoruCiktiIliskileri
                .Select(sc => new QuestionDocContributionDto(
                    sc.DocId,
                    docler.FirstOrDefault(d => d.Id == sc.DocId)?.Kod ?? $"DÖÇ#{sc.DocId}",
                    sc.KatkiYuzdesi))
                .OrderBy(x => x.DocKod)
                .ToList();

            soruListesi.Add(new QuestionAnalysisDto(
                soru.Id,
                soru.SoruNo,
                soru.Baslik,
                soru.MaksimumPuan,
                degerlendirilenSayi,
                bosSayisi,
                ortalama,
                basariYuzdesi,
                olculdu,
                null,
                docKatkilari));
        }

        // Başarı sıralaması (yüksekten düşüğe)
        var siralananSoruIdleri = soruListesi
            .Where(s => s.Olculdu && s.BasariYuzdesi.HasValue)
            .OrderByDescending(s => s.BasariYuzdesi!.Value)
            .ThenBy(s => s.SoruNo)
            .Select((s, idx) => (s.SoruId, Rank: idx + 1))
            .ToDictionary(x => x.SoruId, x => x.Rank);

        soruListesi = soruListesi
            .Select(s => siralananSoruIdleri.TryGetValue(s.SoruId, out var r) ? s with { BasariSirasi = r } : s)
            .ToList();

        // 2. DÖÇ kazanım analizi (Bölüm 7.2)
        var docAnalizTemp = new List<(DersOgrenmeCiktisi Doc, bool Olculdu, decimal? Yuzde, int SoruSayisi)>();
        foreach (var doc in docler.OrderBy(d => d.Sira).ThenBy(d => d.Kod))
        {
            decimal atfedilenPuan = 0m;
            decimal atfedilenMaxPuan = 0m;
            int iliskiliSoruSayisi = 0;

            foreach (var soru in sorular)
            {
                var iliski = soru.SoruCiktiIliskileri.FirstOrDefault(sc => sc.DocId == doc.Id && sc.KatkiYuzdesi > 0m);
                if (iliski is null) continue;

                iliskiliSoruSayisi++;
                var oran = iliski.KatkiYuzdesi / 100m;
                var degerlendirilen = soru.OgrenciCevaplari.Where(c => c.AlinanPuan.HasValue).ToList();
                if (degerlendirilen.Count == 0) continue;

                atfedilenPuan += degerlendirilen.Sum(c => c.AlinanPuan!.Value) * oran;
                atfedilenMaxPuan += (soru.MaksimumPuan * degerlendirilen.Count) * oran;
            }

            bool olculdu = atfedilenMaxPuan > 0m;
            decimal? kazanimYuzdesi = olculdu ? Math.Round((atfedilenPuan / atfedilenMaxPuan) * 100m, 2) : null;
            docAnalizTemp.Add((doc, olculdu, kazanimYuzdesi, iliskiliSoruSayisi));
        }

        // Öncelik sırası: en düşük kazanım 1. öncelik; ölçülmeyenler en sonda
        var oncelikSirasiMap = docAnalizTemp
            .OrderBy(x => x.Olculdu ? 0 : 1)
            .ThenBy(x => x.Yuzde ?? decimal.MaxValue)
            .ThenBy(x => x.Doc.Sira)
            .Select((x, idx) => (x.Doc.Id, Rank: idx + 1))
            .ToDictionary(x => x.Id, x => x.Rank);

        var docAnalizleri = docAnalizTemp.Select(item =>
        {
            var (seviye, etiket) = EvaluateThreshold(item.Yuzde, esikler);
            var hedefinAltinda = !item.Olculdu || (item.Yuzde.HasValue && item.Yuzde.Value < item.Doc.HedefKazanimYuzdesi);
            var oneri = GenerateRuleBasedRecommendation(
                item.Doc.IliskiliKonu,
                item.Doc.Aciklama,
                item.Yuzde,
                item.Doc.HedefKazanimYuzdesi,
                item.Olculdu);

            return new DocAnalysisDto(
                item.Doc.Id,
                item.Doc.Kod,
                item.Doc.Aciklama,
                item.Doc.IliskiliKonu,
                item.Doc.HedefKazanimYuzdesi,
                item.Olculdu,
                item.Yuzde,
                seviye,
                etiket,
                hedefinAltinda,
                item.SoruSayisi,
                oncelikSirasiMap[item.Doc.Id],
                oneri);
        }).ToList();

        var docLookup = docAnalizleri.ToDictionary(d => d.DocId);

        // 3. PÇ analiz (Bölüm 7.3)
        var pcAnalizleri = new List<PcAnalysisDto>();
        foreach (var pc in pcler.OrderBy(p => p.Sira).ThenBy(p => p.Kod))
        {
            var ilgiliBaglar = docPcIliskileri
                .Where(r => r.PcId == pc.Id && r.IliskiAgirligi > 0 && docLookup.ContainsKey(r.DocId))
                .ToList();

            decimal agirlikliToplam = 0m;
            int toplamAgirlik = 0;
            int olculenDocSayisi = 0;

            foreach (var bag in ilgiliBaglar)
            {
                var docSonuc = docLookup[bag.DocId];
                if (!docSonuc.Olculdu || !docSonuc.KazanimYuzdesi.HasValue)
                    continue;

                agirlikliToplam += docSonuc.KazanimYuzdesi.Value * bag.IliskiAgirligi;
                toplamAgirlik += bag.IliskiAgirligi;
                olculenDocSayisi++;
            }

            bool olculdu = toplamAgirlik > 0;
            decimal? katkiYuzdesi = olculdu ? Math.Round(agirlikliToplam / toplamAgirlik, 2) : null;
            var (seviye, etiket) = EvaluateThreshold(katkiYuzdesi, esikler);

            pcAnalizleri.Add(new PcAnalysisDto(
                pc.Id,
                pc.Kod,
                pc.Aciklama,
                olculdu,
                katkiYuzdesi,
                toplamAgirlik,
                olculenDocSayisi,
                seviye,
                etiket));
        }

        // Genel başarı ortalaması (ölçülen sorular üzerinden toplam alınan / toplam olası)
        decimal genelAlinan = 0m;
        decimal genelMax = 0m;
        foreach (var soru in sorular)
        {
            var degerlendirilen = soru.OgrenciCevaplari.Where(c => c.AlinanPuan.HasValue).ToList();
            if (degerlendirilen.Count == 0) continue;
            genelAlinan += degerlendirilen.Sum(c => c.AlinanPuan!.Value);
            genelMax += soru.MaksimumPuan * degerlendirilen.Count;
        }
        decimal? genelOrtalama = genelMax > 0m ? Math.Round((genelAlinan / genelMax) * 100m, 2) : null;

        var oncelikliListe = docAnalizleri
            .OrderBy(d => d.OncelikSirasi)
            .ToList();

        return new ExamAnalysisReportDto(
            ders.Id,
            ders.Kod,
            ders.Ad,
            ders.Program?.ProgramAdi ?? "",
            ders.Program?.BolumAdi ?? "",
            sinav?.AkademikYil ?? ders.AkademikYil,
            sinav?.Donem ?? ders.Donem,
            ders.OgretimElemani?.AdSoyad ?? "Atanmadı",
            sinav?.Id,
            sinav?.Ad ?? "Tüm Sınavlar (Genel)",
            sinav?.Tur ?? "Birleşik",
            sinav?.Tarih,
            toplamOgrenci,
            evaluatedStudentIds.Count,
            genelOrtalama,
            esikler,
            DateTime.Now,
            HesaplamaModeliNotuText,
            soruListesi,
            docAnalizleri,
            pcAnalizleri,
            oncelikliListe);
    }

    public async Task<ExamAnalysisReportDto?> GetExamAnalysisAsync(MedekDbContext db, int sinavId)
    {
        var sinav = await db.Sinavlar
            .Include(s => s.Ders).ThenInclude(d => d.Program).ThenInclude(p => p.ProgramCiktilari)
            .Include(s => s.Ders).ThenInclude(d => d.OgretimElemani)
            .Include(s => s.Ders).ThenInclude(d => d.DersOgrenmeCiktilari)
            .Include(s => s.Ders).ThenInclude(d => d.Ogrenciler)
            .Include(s => s.Sorular).ThenInclude(q => q.SoruCiktiIliskileri)
            .Include(s => s.Sorular).ThenInclude(q => q.OgrenciCevaplari)
            .FirstOrDefaultAsync(s => s.Id == sinavId);

        if (sinav is null) return null;

        var docIds = sinav.Ders.DersOgrenmeCiktilari.Select(d => d.Id).ToList();
        var docPcIliskileri = await db.CiktiIliskileri
            .Where(r => docIds.Contains(r.DocId))
            .ToListAsync();

        return CalculateReport(
            sinav.Ders,
            sinav,
            sinav.Ders.DersOgrenmeCiktilari.ToList(),
            sinav.Ders.Program.ProgramCiktilari.ToList(),
            docPcIliskileri,
            sinav.Sorular.ToList(),
            sinav.Ders.Ogrenciler.ToList());
    }

    public async Task<CourseComparisonDto?> GetCourseComparisonAsync(MedekDbContext db, int dersId)
    {
        var ders = await db.Dersler
            .Include(d => d.Program).ThenInclude(p => p.ProgramCiktilari)
            .Include(d => d.OgretimElemani)
            .Include(d => d.DersOgrenmeCiktilari)
            .Include(d => d.Ogrenciler)
            .Include(d => d.Sinavlar).ThenInclude(s => s.Sorular).ThenInclude(q => q.SoruCiktiIliskileri)
            .Include(d => d.Sinavlar).ThenInclude(s => s.Sorular).ThenInclude(q => q.OgrenciCevaplari)
            .FirstOrDefaultAsync(d => d.Id == dersId);

        if (ders is null) return null;

        var docler = ders.DersOgrenmeCiktilari.OrderBy(d => d.Sira).ThenBy(d => d.Kod).ToList();
        var docIds = docler.Select(d => d.Id).ToList();
        var docPcIliskileri = await db.CiktiIliskileri.Where(r => docIds.Contains(r.DocId)).ToListAsync();

        var items = new List<ExamComparisonItemDto>();
        foreach (var sinav in ders.Sinavlar.OrderBy(s => s.Tarih).ThenBy(s => s.Id))
        {
            var report = CalculateReport(
                ders,
                sinav,
                docler,
                ders.Program.ProgramCiktilari.ToList(),
                docPcIliskileri,
                sinav.Sorular.ToList(),
                ders.Ogrenciler.ToList());

            items.Add(new ExamComparisonItemDto(
                sinav.Id,
                sinav.Ad,
                sinav.Tur,
                sinav.Tarih,
                sinav.AkademikYil,
                sinav.Donem,
                report.GenelBasariOrtalamasi,
                report.DocAnalizleri.ToDictionary(d => d.Kod, d => d.KazanimYuzdesi)));
        }

        return new CourseComparisonDto(
            ders.Id,
            ders.Kod,
            ders.Ad,
            docler.Select(d => d.Kod).ToList(),
            items);
    }
}
