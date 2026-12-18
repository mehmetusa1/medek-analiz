namespace Medek.Api.Dtos;

public record LoginRequest(string Eposta, string Parola);
public record UserDto(int Id, string AdSoyad, string Eposta, string Rol);
public record ChangePasswordRequest(string MevcutParola, string YeniParola);
public record UserListItemDto(int Id, string AdSoyad, string Eposta, string Rol, int DersSayisi, DateTime OlusturmaTarihi);
public record CreateUserRequest(string AdSoyad, string Eposta, string Rol, string Parola);
public record ResetPasswordRequest(string YeniParola);
public record AssignInstructorRequest(int? KullaniciId);

public record ProgramDto(int Id, string Kod, string ProgramAdi, string BolumAdi);
public record CreateProgramRequest(string Kod, string ProgramAdi, string BolumAdi);

public record ProgramCiktisiDto(int Id, int ProgramId, string Kod, string Aciklama, int Sira);
public record UpsertProgramCiktisiRequest(string Kod, string Aciklama, int Sira);

public record CourseSummaryDto(
    int Id,
    int ProgramId,
    string ProgramAdi,
    string BolumAdi,
    string Kod,
    string Ad,
    string AkademikYil,
    string Donem,
    int Kredi,
    int Akts,
    string OgretimElemani,
    ThresholdsDto Esikler,
    int DocSayisi,
    int SinavSayisi,
    int OgrenciSayisi,
    int? OgretimElemaniId = null
);

public record CreateCourseRequest(
    int ProgramId,
    string Kod,
    string Ad,
    string AkademikYil,
    string Donem,
    int Kredi,
    int Akts
);

public record UpdateThresholdsRequest(decimal CokIyi, decimal Yeterli, decimal Gelistirilmeli);

public record DocDto(int Id, int DersId, string Kod, string Aciklama, string IliskiliKonu, decimal HedefKazanimYuzdesi, int Sira);
public record UpsertDocRequest(string Kod, string Aciklama, string IliskiliKonu, decimal HedefKazanimYuzdesi, int Sira);

public record MatrixCellDto(int DocId, int PcId, int IliskiAgirligi);
public record MatrixResponseDto(
    int DersId,
    List<DocDto> Docler,
    List<ProgramCiktisiDto> Pcler,
    List<MatrixCellDto> Hucreler
);
public record SaveMatrixRequest(List<MatrixCellDto> Hucreler);

public record QuestionDocInput(int DocId, decimal KatkiYuzdesi);
public record QuestionDto(int Id, int SoruNo, string Baslik, decimal MaksimumPuan, List<QuestionDocInput> Katkilar);
public record ExamSummaryDto(int Id, int DersId, string Ad, string Tur, DateTime Tarih, string AkademikYil, string Donem, decimal ToplamPuan, int SoruSayisi);
public record ExamDetailDto(
    int Id,
    int DersId,
    string Ad,
    string Tur,
    DateTime Tarih,
    string AkademikYil,
    string Donem,
    decimal ToplamPuan,
    List<QuestionDto> Sorular
);

public record CreateExamRequest(
    string Ad,
    string Tur,
    DateTime Tarih,
    string AkademikYil,
    string Donem,
    List<CreateQuestionInput> Sorular
);

public record CreateQuestionInput(
    int SoruNo,
    string Baslik,
    decimal MaksimumPuan,
    List<QuestionDocInput> Katkilar
);

public record StudentDto(int Id, int DersId, string OgrenciNo, string AdSoyad);
public record CreateStudentRequest(string OgrenciNo, string AdSoyad);

public record ScoreCellDto(int OgrenciId, int SoruId, decimal? AlinanPuan, string DegerlendirmeDurumu);
public record ExamScoreGridDto(
    int SinavId,
    string SinavAd,
    List<StudentDto> Ogrenciler,
    List<QuestionDto> Sorular,
    List<ScoreCellDto> Puanlar
);
public record SaveScoresRequest(List<ScoreCellInput> Puanlar);
public record ScoreCellInput(int OgrenciId, int SoruId, decimal? AlinanPuan);

public record ExcelImportResultDto(int IslenenHucre, int EklenenOgrenci, List<string> Uyarilar);

public record ImprovementDto(
    int Id,
    int DersId,
    int DocId,
    string DocKod,
    string IliskiliKonu,
    string FaaliyetAciklamasi,
    string OneriKaynagi,
    string SorumluKisi,
    DateTime? HedefTarih,
    string Durum,
    decimal? OncekiKazanimYuzdesi,
    decimal? SonrakiKazanimYuzdesi,
    string IzlemeNotu,
    DateTime OlusturmaTarihi
);

public record UpsertImprovementRequest(
    int DocId,
    string IliskiliKonu,
    string FaaliyetAciklamasi,
    string OneriKaynagi,
    string SorumluKisi,
    DateTime? HedefTarih,
    string Durum,
    decimal? OncekiKazanimYuzdesi,
    decimal? SonrakiKazanimYuzdesi,
    string IzlemeNotu
);
