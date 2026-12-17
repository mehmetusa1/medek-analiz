using ClosedXML.Excel;
using Medek.Api.Dtos;
using Medek.Api.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Medek.Api.Services;

public class ExportService
{
    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateScoresTemplate(Sinav sinav, List<Ogrenci> ogrenciler, List<Soru> sorular)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Puan_Girisi");

        ws.Cell(1, 1).Value = "OgrenciNo";
        ws.Cell(1, 2).Value = "AdSoyad";

        var orderedQuestions = sorular.OrderBy(s => s.SoruNo).ToList();
        for (int i = 0; i < orderedQuestions.Count; i++)
        {
            var q = orderedQuestions[i];
            ws.Cell(1, 3 + i).Value = $"S{q.SoruNo} (Max:{q.MaksimumPuan:0.##})";
        }

        var headerRange = ws.Range(1, 1, 1, 2 + orderedQuestions.Count);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.Black;
        headerRange.Style.Font.FontColor = XLColor.White;

        var orderedStudents = ogrenciler.OrderBy(o => o.OgrenciNo).ToList();
        for (int r = 0; r < orderedStudents.Count; r++)
        {
            var st = orderedStudents[r];
            ws.Cell(r + 2, 1).Value = st.OgrenciNo;
            ws.Cell(r + 2, 2).Value = st.AdSoyad;

            for (int c = 0; c < orderedQuestions.Count; c++)
            {
                var q = orderedQuestions[c];
                var existing = q.OgrenciCevaplari.FirstOrDefault(x => x.OgrenciId == st.Id);
                if (existing?.AlinanPuan is decimal val)
                {
                    ws.Cell(r + 2, 3 + c).Value = val;
                }
            }
        }

        ws.Columns().AdjustToContents();

        var infoWs = wb.Worksheets.Add("Kilavuz");
        infoWs.Cell(1, 1).Value = "MEDEK Puan Aktarım Kılavuzu";
        infoWs.Cell(1, 1).Style.Font.Bold = true;
        infoWs.Cell(2, 1).Value = $"Sınav: {sinav.Ad} ({sinav.Tur})";
        infoWs.Cell(3, 1).Value = "Boş bırakılan hücreler 'puan girilmedi (NULL)' olarak değerlendirilir; '0' yazılan hücreler sıfır puan olarak hesaplamaya katılır.";
        infoWs.Cell(4, 1).Value = "Soru maksimum puanını aşan değerler aktarım sırasında reddedilir.";
        infoWs.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] GenerateAnalysisExcel(ExamAnalysisReportDto report)
    {
        using var wb = new XLWorkbook();

        // 1. Özet Sayfası
        var summary = wb.Worksheets.Add("Ozet");
        summary.Cell(1, 1).Value = "MEDEK ÖĞRENME VE PROGRAM ÇIKTILARI ANALİZ RAPORU";
        summary.Cell(1, 1).Style.Font.Bold = true;
        summary.Cell(1, 1).Style.Font.FontSize = 14;

        var meta = new (string K, string V)[]
        {
            ("Program / Bölüm", $"{report.ProgramAdi} / {report.BolumAdi}"),
            ("Ders", $"{report.DersKod} — {report.DersAd}"),
            ("Akademik Yıl / Dönem", $"{report.AkademikYil} {report.Donem}"),
            ("Öğretim Elemanı", report.OgretimElemani),
            ("Sınav", $"{report.SinavAd} ({report.SinavTuru})"),
            ("Öğrenci Sayısı", $"{report.DegerlendirilenOgrenciSayisi} / {report.ToplamOgrenciSayisi}"),
            ("Genel Başarı Ortalaması", report.GenelBasariOrtalamasi.HasValue ? $"%{report.GenelBasariOrtalamasi:0.00}" : "Ölçülmedi"),
            ("Eşikler", $"Çok İyi >= %{report.Esikler.CokIyi} | Yeterli >= %{report.Esikler.Yeterli} | Geliştirilmeli >= %{report.Esikler.Gelistirilmeli} | Kritik < %{report.Esikler.Gelistirilmeli}"),
            ("Analiz Tarihi", report.AnalizTarihi.ToString("dd.MM.yyyy HH:mm")),
            ("Ölçme Modeli Notu", report.HesaplamaModeliNotu)
        };

        for (int i = 0; i < meta.Length; i++)
        {
            summary.Cell(i + 3, 1).Value = meta[i].K;
            summary.Cell(i + 3, 1).Style.Font.Bold = true;
            summary.Cell(i + 3, 2).Value = meta[i].V;
        }
        summary.Columns().AdjustToContents();

        // 2. Soru Analizi
        var qWs = wb.Worksheets.Add("Soru_Analizi");
        string[] qHeaders = ["Soru No", "Başlık", "Max Puan", "Değerlendirilen", "Boş", "Ortalama", "Başarı %", "Başarı Sırası", "İlişkili DÖÇ"];
        WriteHeaderRow(qWs, qHeaders);
        for (int i = 0; i < report.SoruAnalizleri.Count; i++)
        {
            var q = report.SoruAnalizleri[i];
            int r = i + 2;
            qWs.Cell(r, 1).Value = $"S{q.SoruNo}";
            qWs.Cell(r, 2).Value = q.Baslik;
            qWs.Cell(r, 3).Value = q.MaksimumPuan;
            qWs.Cell(r, 4).Value = q.DegerlendirilenOgrenciSayisi;
            qWs.Cell(r, 5).Value = q.BosBirakilanSayisi;
            qWs.Cell(r, 6).Value = q.OrtalamaPuan.HasValue ? q.OrtalamaPuan.Value : "Ölçülmedi";
            qWs.Cell(r, 7).Value = q.BasariYuzdesi.HasValue ? q.BasariYuzdesi.Value : "Ölçülmedi";
            qWs.Cell(r, 8).Value = q.BasariSirasi.HasValue ? q.BasariSirasi.Value : "-";
            qWs.Cell(r, 9).Value = string.Join(", ", q.IliskiliDocler.Select(d => $"{d.DocKod} (%{d.KatkiYuzdesi:0.##})"));
        }
        qWs.Columns().AdjustToContents();

        // 3. DÖÇ Analizi
        var dWs = wb.Worksheets.Add("DOC_Analizi");
        string[] dHeaders = ["Öncelik", "Kod", "Açıklama", "İlişkili Konu", "Hedef %", "Kazanım %", "Durum", "Önerilen Faaliyet"];
        WriteHeaderRow(dWs, dHeaders);
        var orderedDocs = report.OncelikliIyilestirmeListesi;
        for (int i = 0; i < orderedDocs.Count; i++)
        {
            var d = orderedDocs[i];
            int r = i + 2;
            dWs.Cell(r, 1).Value = d.OncelikSirasi;
            dWs.Cell(r, 2).Value = d.Kod;
            dWs.Cell(r, 3).Value = d.Aciklama;
            dWs.Cell(r, 4).Value = d.IliskiliKonu;
            dWs.Cell(r, 5).Value = d.HedefKazanimYuzdesi;
            dWs.Cell(r, 6).Value = d.KazanimYuzdesi.HasValue ? d.KazanimYuzdesi.Value : "Ölçülmedi";
            dWs.Cell(r, 7).Value = d.DurumEtiketi;
            dWs.Cell(r, 8).Value = d.OnerilenFaaliyet;
        }
        dWs.Columns().AdjustToContents();

        // 4. PÇ Analizi
        var pWs = wb.Worksheets.Add("PC_Analizi");
        string[] pHeaders = ["Kod", "Açıklama", "Ölçülen DÖÇ Sayısı", "Toplam Ağırlık", "Ders Katkı %", "Durum"];
        WriteHeaderRow(pWs, pHeaders);
        for (int i = 0; i < report.PcAnalizleri.Count; i++)
        {
            var p = report.PcAnalizleri[i];
            int r = i + 2;
            pWs.Cell(r, 1).Value = p.Kod;
            pWs.Cell(r, 2).Value = p.Aciklama;
            pWs.Cell(r, 3).Value = p.OlculenDocSayisi;
            pWs.Cell(r, 4).Value = p.ToplamIliskiAgirligi;
            pWs.Cell(r, 5).Value = p.KatkiYuzdesi.HasValue ? p.KatkiYuzdesi.Value : "Ölçülmedi";
            pWs.Cell(r, 6).Value = p.DurumEtiketi;
        }
        pWs.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] GenerateAnalysisPdf(ExamAnalysisReportDto report)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Background(Colors.Black).Padding(16).Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("MEDEK.").FontSize(26).ExtraBold().FontColor(Colors.White).LetterSpacing(-0.04f);
                            left.Item().Text("ÖĞRENME VE PROGRAM ÇIKTILARI ANALİZ RAPORU").FontSize(9).SemiBold().FontColor(Colors.Grey.Lighten2);
                        });
                        row.ConstantItem(160).AlignRight().AlignMiddle().Column(right =>
                        {
                            right.Item().AlignRight().Text($"{report.AkademikYil} / {report.Donem}").FontSize(9).Bold().FontColor(Colors.White);
                            right.Item().AlignRight().Text(report.AnalizTarihi.ToString("dd.MM.yyyy HH:mm")).FontSize(8.5f).FontColor(Colors.Grey.Lighten2);
                        });
                    });
                    col.Item().Height(10);
                });

                page.Content().Column(col =>
                {
                    col.Spacing(14);

                    // Metadata & KPI Strip
                    col.Item().Border(1).BorderColor(Colors.Black).Padding(10).Row(row =>
                    {
                        row.RelativeItem(2).Column(c =>
                        {
                            c.Item().Text($"{report.DersKod} — {report.DersAd}").FontSize(11).Bold();
                            c.Item().Text($"{report.ProgramAdi} ({report.BolumAdi})").FontSize(8.5f).FontColor(Colors.Grey.Darken2);
                            c.Item().Text($"Öğretim Elemanı: {report.OgretimElemani} | Sınav: {report.SinavAd} ({report.SinavTuru})").FontSize(8.5f);
                        });
                        row.ConstantItem(120).BorderLeft(1).BorderColor(Colors.Grey.Lighten1).PaddingLeft(10).AlignRight().Column(c =>
                        {
                            c.Item().AlignRight().Text("GENEL BAŞARI").FontSize(7.5f).SemiBold().FontColor(Colors.Grey.Darken2);
                            c.Item().AlignRight().Text(report.GenelBasariOrtalamasi.HasValue ? $"%{report.GenelBasariOrtalamasi:0.00}" : "ÖLÇÜLMEDİ").FontSize(16).ExtraBold();
                            c.Item().AlignRight().Text($"Öğrenci: {report.DegerlendirilenOgrenciSayisi}/{report.ToplamOgrenciSayisi}").FontSize(8);
                        });
                    });

                    // 1. Soru Analizi Tablosu
                    col.Item().Text("01 / SORU BAZLI ANALİZ").FontSize(11).ExtraBold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(36);
                            cols.RelativeColumn(2.4f);
                            cols.ConstantColumn(45);
                            cols.ConstantColumn(48);
                            cols.ConstantColumn(52);
                            cols.ConstantColumn(42);
                            cols.RelativeColumn(1.6f);
                        });

                        table.Header(h =>
                        {
                            foreach (var title in new[] { "Soru", "Başlık", "Max", "Ort.", "Başarı %", "Sıra", "İlişkili DÖÇ" })
                                h.Cell().Background(Colors.Black).Padding(5).Text(title).FontSize(8).Bold().FontColor(Colors.White);
                        });

                        foreach (var q in report.SoruAnalizleri)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"S{q.SoruNo}").Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(q.Baslik);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"{q.MaksimumPuan:0.##}");
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(q.OrtalamaPuan.HasValue ? $"{q.OrtalamaPuan:0.00}" : "-");
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(q.BasariYuzdesi.HasValue ? $"%{q.BasariYuzdesi:0.00}" : "Ölçülmedi").Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(q.BasariSirasi.HasValue ? $"#{q.BasariSirasi}" : "-");
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(string.Join(", ", q.IliskiliDocler.Select(d => $"{d.DocKod} %{d.KatkiYuzdesi:0}")));
                        }
                    });

                    // 2. DÖÇ Analizi & Önceliklendirme
                    col.Item().Text("02 / DERS ÖĞRENME ÇIKTILARI (DÖÇ) KAZANIM VE ÖNCELİKLENDİRME").FontSize(11).ExtraBold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(30);
                            cols.ConstantColumn(42);
                            cols.RelativeColumn(2.2f);
                            cols.ConstantColumn(54);
                            cols.ConstantColumn(80);
                            cols.RelativeColumn(2.2f);
                        });

                        table.Header(h =>
                        {
                            foreach (var title in new[] { "Önc.", "Kod", "Çıktı / Konu", "Kazanım", "Durum", "Önerilen Faaliyet" })
                                h.Cell().Background(Colors.Black).Padding(5).Text(title).FontSize(8).Bold().FontColor(Colors.White);
                        });

                        foreach (var d in report.OncelikliIyilestirmeListesi)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"#{d.OncelikSirasi}").Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.Kod).Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"{d.Aciklama}");
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.KazanimYuzdesi.HasValue ? $"%{d.KazanimYuzdesi:0.00}" : "Ölçülmedi").Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.DurumEtiketi).FontSize(8);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(d.OnerilenFaaliyet).FontSize(8);
                        }
                    });

                    // 3. PÇ Analizi
                    col.Item().Text("03 / PROGRAM ÇIKTILARI (PÇ) DERS BAZLI KATKI GÖSTERGELERİ").FontSize(11).ExtraBold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.ConstantColumn(42);
                            cols.RelativeColumn(3f);
                            cols.ConstantColumn(56);
                            cols.ConstantColumn(60);
                            cols.ConstantColumn(95);
                        });

                        table.Header(h =>
                        {
                            foreach (var title in new[] { "Kod", "Program Çıktısı", "Ağırlık", "Katkı %", "Durum" })
                                h.Cell().Background(Colors.Black).Padding(5).Text(title).FontSize(8).Bold().FontColor(Colors.White);
                        });

                        foreach (var p in report.PcAnalizleri)
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(p.Kod).Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(p.Aciklama);
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"{p.ToplamIliskiAgirligi} ({p.OlculenDocSayisi} DÖÇ)");
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(p.KatkiYuzdesi.HasValue ? $"%{p.KatkiYuzdesi:0.00}" : "Ölçülmedi").Bold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(p.DurumEtiketi).FontSize(8);
                        }
                    });

                    // Eşikler ve Akreditasyon Notu
                    col.Item().Background(Colors.Grey.Lighten4).BorderLeft(3).BorderColor(Colors.Black).Padding(8).Column(c =>
                    {
                        c.Item().Text($"Eşikler: Çok İyi >= %{report.Esikler.CokIyi} | Yeterli >= %{report.Esikler.Yeterli} | Geliştirilmeli >= %{report.Esikler.Gelistirilmeli} | Kritik < %{report.Esikler.Gelistirilmeli}")
                            .FontSize(8).SemiBold();
                        c.Item().PaddingTop(4).Text(report.HesaplamaModeliNotu).FontSize(8).FontColor(Colors.Grey.Darken2);
                    });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("MEDEK Sınav Analizi ve Sürekli İyileştirme Yazılımı  •  Sayfa ").FontSize(8).FontColor(Colors.Grey.Darken1);
                    x.CurrentPageNumber().FontSize(8).Bold();
                    x.Span(" / ").FontSize(8);
                    x.TotalPages().FontSize(8).Bold();
                });
            });
        }).GeneratePdf();
    }

    private static void WriteHeaderRow(IXLWorksheet ws, string[] headers)
    {
        for (int i = 0; i < headers.Length; i++)
            ws.Cell(1, i + 1).Value = headers[i];

        var range = ws.Range(1, 1, 1, headers.Length);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.Black;
        range.Style.Font.FontColor = XLColor.White;
    }
}
