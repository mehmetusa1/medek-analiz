using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Medek.Api.Models;

[Table("Kullanicilar")]
public class Kullanici
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    [Required, MaxLength(160)]
    public string Eposta { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Rol { get; set; } = "OgretimElemani"; // Yonetici | OgretimElemani

    [Required, MaxLength(400)]
    public string ParolaOzeti { get; set; } = string.Empty;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;

    public ICollection<Ders> Dersler { get; set; } = new List<Ders>();
}

[Table("Programlar")]
public class AkademikProgram
{
    public int Id { get; set; }

    [Required, MaxLength(160)]
    public string ProgramAdi { get; set; } = string.Empty;

    [Required, MaxLength(160)]
    public string BolumAdi { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Kod { get; set; } = string.Empty;

    public ICollection<ProgramCiktisi> ProgramCiktilari { get; set; } = new List<ProgramCiktisi>();
    public ICollection<Ders> Dersler { get; set; } = new List<Ders>();
}

[Table("ProgramCiktilari")]
public class ProgramCiktisi
{
    public int Id { get; set; }
    public int ProgramId { get; set; }
    public AkademikProgram Program { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Kod { get; set; } = string.Empty; // PÇ1, PÇ2...

    [Required, MaxLength(600)]
    public string Aciklama { get; set; } = string.Empty;

    public int Sira { get; set; }

    public ICollection<CiktiIliskisi> CiktiIliskileri { get; set; } = new List<CiktiIliskisi>();
}

[Table("Dersler")]
public class Ders
{
    public int Id { get; set; }
    public int ProgramId { get; set; }
    public AkademikProgram Program { get; set; } = null!;

    public int? OgretimElemaniId { get; set; }
    public Kullanici? OgretimElemani { get; set; }

    [Required, MaxLength(30)]
    public string Kod { get; set; } = string.Empty;

    [Required, MaxLength(160)]
    public string Ad { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string AkademikYil { get; set; } = "2026-2027";

    [Required, MaxLength(20)]
    public string Donem { get; set; } = "Güz";

    public int Kredi { get; set; } = 3;
    public int Akts { get; set; } = 5;

    // Kurum / ders bazlı özelleştirilebilir eşikler
    [Column(TypeName = "decimal(5,2)")]
    public decimal EsikCokIyi { get; set; } = 85m;

    [Column(TypeName = "decimal(5,2)")]
    public decimal EsikYeterli { get; set; } = 70m;

    [Column(TypeName = "decimal(5,2)")]
    public decimal EsikGelistirilmeli { get; set; } = 50m;

    public ICollection<DersOgrenmeCiktisi> DersOgrenmeCiktilari { get; set; } = new List<DersOgrenmeCiktisi>();
    public ICollection<Ogrenci> Ogrenciler { get; set; } = new List<Ogrenci>();
    public ICollection<Sinav> Sinavlar { get; set; } = new List<Sinav>();
    public ICollection<AnalizSonucu> AnalizSonuclari { get; set; } = new List<AnalizSonucu>();
    public ICollection<IyilestirmeFaaliyeti> IyilestirmeFaaliyetleri { get; set; } = new List<IyilestirmeFaaliyeti>();
}

[Table("DersOgrenmeCiktilari")]
public class DersOgrenmeCiktisi
{
    public int Id { get; set; }
    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Kod { get; set; } = string.Empty; // DÖÇ1, DÖÇ2...

    [Required, MaxLength(600)]
    public string Aciklama { get; set; } = string.Empty;

    [MaxLength(200)]
    public string IliskiliKonu { get; set; } = string.Empty;

    [Column(TypeName = "decimal(5,2)")]
    public decimal HedefKazanimYuzdesi { get; set; } = 70m;

    public int Sira { get; set; }

    public ICollection<CiktiIliskisi> CiktiIliskileri { get; set; } = new List<CiktiIliskisi>();
    public ICollection<SoruCiktiIliskisi> SoruCiktiIliskileri { get; set; } = new List<SoruCiktiIliskisi>();
    public ICollection<IyilestirmeFaaliyeti> IyilestirmeFaaliyetleri { get; set; } = new List<IyilestirmeFaaliyeti>();
}

[Table("CiktiIliskileri")]
public class CiktiIliskisi
{
    public int Id { get; set; }
    public int DocId { get; set; }
    public DersOgrenmeCiktisi Doc { get; set; } = null!;

    public int PcId { get; set; }
    public ProgramCiktisi Pc { get; set; } = null!;

    // 0 = ilişki yok, 1 = düşük, 2 = orta, 3 = yüksek
    [Range(0, 3)]
    public int IliskiAgirligi { get; set; }
}

[Table("Ogrenciler")]
public class Ogrenci
{
    public int Id { get; set; }
    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    [Required, MaxLength(40)]
    public string OgrenciNo { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string AdSoyad { get; set; } = string.Empty;

    public ICollection<OgrenciCevabi> Cevaplar { get; set; } = new List<OgrenciCevabi>();
}

[Table("Sinavlar")]
public class Sinav
{
    public int Id { get; set; }
    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    [Required, MaxLength(120)]
    public string Ad { get; set; } = string.Empty;

    [Required, MaxLength(40)]
    public string Tur { get; set; } = "Vize"; // Vize | Final | Bütünleme | Proje | Quiz

    public DateTime Tarih { get; set; } = DateTime.Today;

    [Required, MaxLength(20)]
    public string AkademikYil { get; set; } = "2026-2027";

    [Required, MaxLength(20)]
    public string Donem { get; set; } = "Güz";

    [Column(TypeName = "decimal(6,2)")]
    public decimal ToplamPuan { get; set; } = 100m;

    public ICollection<Soru> Sorular { get; set; } = new List<Soru>();
    public ICollection<AnalizSonucu> AnalizSonuclari { get; set; } = new List<AnalizSonucu>();
}

[Table("Sorular")]
public class Soru
{
    public int Id { get; set; }
    public int SinavId { get; set; }
    public Sinav Sinav { get; set; } = null!;

    public int SoruNo { get; set; }

    [MaxLength(200)]
    public string Baslik { get; set; } = string.Empty;

    [Column(TypeName = "decimal(6,2)")]
    public decimal MaksimumPuan { get; set; }

    public ICollection<SoruCiktiIliskisi> SoruCiktiIliskileri { get; set; } = new List<SoruCiktiIliskisi>();
    public ICollection<OgrenciCevabi> OgrenciCevaplari { get; set; } = new List<OgrenciCevabi>();
}

[Table("SoruCiktiIliskileri")]
public class SoruCiktiIliskisi
{
    public int Id { get; set; }
    public int SoruId { get; set; }
    public Soru Soru { get; set; } = null!;

    public int DocId { get; set; }
    public DersOgrenmeCiktisi Doc { get; set; } = null!;

    [Column(TypeName = "decimal(5,2)")]
    public decimal KatkiYuzdesi { get; set; } = 100m; // Soru bazında toplam = 100
}

[Table("OgrenciCevaplari")]
public class OgrenciCevabi
{
    public int Id { get; set; }
    public int OgrenciId { get; set; }
    public Ogrenci Ogrenci { get; set; } = null!;

    public int SoruId { get; set; }
    public Soru Soru { get; set; } = null!;

    // NULL = puan girilmedi (boş hücre); 0 = değerlendirildi ve sıfır puan aldı
    [Column(TypeName = "decimal(6,2)")]
    public decimal? AlinanPuan { get; set; }

    [Required, MaxLength(30)]
    public string DegerlendirmeDurumu { get; set; } = "Girilmedi"; // Girilmedi | Degerlendirildi | SinavaGirmedi
}

[Table("AnalizSonuclari")]
public class AnalizSonucu
{
    public int Id { get; set; }
    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    public int? SinavId { get; set; }
    public Sinav? Sinav { get; set; }

    [Required, MaxLength(40)]
    public string AnalizDonemi { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string HesaplamaSurumu { get; set; } = "v1.0";

    public string RaporJson { get; set; } = "{}";

    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}

[Table("IyilestirmeFaaliyetleri")]
public class IyilestirmeFaaliyeti
{
    public int Id { get; set; }
    public int DersId { get; set; }
    public Ders Ders { get; set; } = null!;

    public int DocId { get; set; }
    public DersOgrenmeCiktisi Doc { get; set; } = null!;

    [Required, MaxLength(200)]
    public string IliskiliKonu { get; set; } = string.Empty;

    [Required, MaxLength(800)]
    public string FaaliyetAciklamasi { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string OneriKaynagi { get; set; } = "KuralTabanli"; // KuralTabanli | Manuel

    [MaxLength(120)]
    public string SorumluKisi { get; set; } = string.Empty;

    public DateTime? HedefTarih { get; set; }

    [Required, MaxLength(30)]
    public string Durum { get; set; } = "Planlandı"; // Planlandı | Uygulandı | İzlendi

    [Column(TypeName = "decimal(5,2)")]
    public decimal? OncekiKazanimYuzdesi { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? SonrakiKazanimYuzdesi { get; set; }

    [MaxLength(800)]
    public string IzlemeNotu { get; set; } = string.Empty;

    public DateTime OlusturmaTarihi { get; set; } = DateTime.UtcNow;
}
