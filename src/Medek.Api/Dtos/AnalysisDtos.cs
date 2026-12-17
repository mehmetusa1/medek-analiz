namespace Medek.Api.Dtos;

public record ThresholdsDto(
    decimal CokIyi,
    decimal Yeterli,
    decimal Gelistirilmeli
);

public record QuestionAnalysisDto(
    int SoruId,
    int SoruNo,
    string Baslik,
    decimal MaksimumPuan,
    int DegerlendirilenOgrenciSayisi,
    int BosBirakilanSayisi,
    decimal? OrtalamaPuan,
    decimal? BasariYuzdesi,
    bool Olculdu,
    int? BasariSirasi,
    List<QuestionDocContributionDto> IliskiliDocler
);

public record QuestionDocContributionDto(
    int DocId,
    string DocKod,
    decimal KatkiYuzdesi
);

public record DocAnalysisDto(
    int DocId,
    string Kod,
    string Aciklama,
    string IliskiliKonu,
    decimal HedefKazanimYuzdesi,
    bool Olculdu,
    decimal? KazanimYuzdesi,
    string DurumSeviyesi,   // cok_iyi | yeterli | gelistirilmeli | kritik | olculmedi
    string DurumEtiketi,
    bool HedefinAltinda,
    int IliskiliSoruSayisi,
    int OncelikSirasi,
    string OnerilenFaaliyet
);

public record PcAnalysisDto(
    int PcId,
    string Kod,
    string Aciklama,
    bool Olculdu,
    decimal? KatkiYuzdesi,
    int ToplamIliskiAgirligi,
    int OlculenDocSayisi,
    string DurumSeviyesi,
    string DurumEtiketi
);

public record ExamAnalysisReportDto(
    int DersId,
    string DersKod,
    string DersAd,
    string ProgramAdi,
    string BolumAdi,
    string AkademikYil,
    string Donem,
    string OgretimElemani,
    int? SinavId,
    string SinavAd,
    string SinavTuru,
    DateTime? SinavTarihi,
    int ToplamOgrenciSayisi,
    int DegerlendirilenOgrenciSayisi,
    decimal? GenelBasariOrtalamasi,
    ThresholdsDto Esikler,
    DateTime AnalizTarihi,
    string HesaplamaModeliNotu,
    List<QuestionAnalysisDto> SoruAnalizleri,
    List<DocAnalysisDto> DocAnalizleri,
    List<PcAnalysisDto> PcAnalizleri,
    List<DocAnalysisDto> OncelikliIyilestirmeListesi
);

public record ExamComparisonItemDto(
    int SinavId,
    string SinavAd,
    string SinavTuru,
    DateTime Tarih,
    string AkademikYil,
    string Donem,
    decimal? GenelOrtalama,
    Dictionary<string, decimal?> DocKazanimi // Key: DÖÇ Kod -> Yüzde
);

public record CourseComparisonDto(
    int DersId,
    string DersKod,
    string DersAd,
    List<string> DocKodlari,
    List<ExamComparisonItemDto> Sinavlar
);
