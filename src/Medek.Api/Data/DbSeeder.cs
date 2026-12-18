using Medek.Api.Models;
using Medek.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Data;

/// <summary>Örnek hesapların parolaları. Sunucuda ortam değişkeninden gelir (Seed__AdminPassword, Seed__TeacherPassword).</summary>
public sealed record SeedOptions(string? AdminPassword, string? TeacherPassword);

/// <summary>Başlangıç verisi için gerekli ayar eksik ya da geçersiz.</summary>
public sealed class SeedConfigurationException(string message) : Exception(message);

public static class DbSeeder
{
    private const int MinPasswordLength = 10;

    private static string RequirePassword(string? value, string envName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new SeedConfigurationException(
                $"Veritabanı boş ve örnek hesaplar oluşturulacak, ama {envName} ortam değişkeni tanımlı değil. " +
                "Parolayı ortam değişkeni olarak verin (kodda ya da depoda tutmayın).");
        if (value.Length < MinPasswordLength)
            throw new SeedConfigurationException($"{envName} en az {MinPasswordLength} karakter olmalıdır.");
        return value;
    }

    public static async Task SeedAsync(MedekDbContext db, SeedOptions options)
    {
        // Kullanıcılar zaten varsa hiçbir şey yapma (parola ayarı da gerekmez)
        if (await db.Kullanicilar.AnyAsync())
            return;

        var adminPassword = RequirePassword(options.AdminPassword, "Seed__AdminPassword");
        var teacherPassword = RequirePassword(options.TeacherPassword, "Seed__TeacherPassword");

        // 1. Kullanıcılar (Örnek Yönetici & Öğretim Elemanı)
        var yonetici = new Kullanici
        {
            AdSoyad = "Dr. Öğr. Üyesi Ayşe Kaya",
            Eposta = "admin@medek.edu.tr",
            Rol = "Yonetici",
            ParolaOzeti = PasswordService.HashPassword(adminPassword)
        };
        var hoca = new Kullanici
        {
            AdSoyad = "Öğr. Gör. Mehmet Yılmaz",
            Eposta = "hoca@medek.edu.tr",
            Rol = "OgretimElemani",
            ParolaOzeti = PasswordService.HashPassword(teacherPassword)
        };
        db.Kullanicilar.AddRange(yonetici, hoca);
        await db.SaveChangesAsync();

        // 2. Program
        var program = new AkademikProgram
        {
            Kod = "BP-MYO",
            ProgramAdi = "Bilgisayar Programcılığı",
            BolumAdi = "Bilgisayar Teknolojileri Bölümü"
        };
        db.Programlar.Add(program);
        await db.SaveChangesAsync();

        // 3. Program Çıktıları (PÇ1–PÇ5)
        var pcler = new List<ProgramCiktisi>
        {
            new() { ProgramId = program.Id, Kod = "PÇ1", Sira = 1, Aciklama = "Bilişim ve bilgisayar programlama alanındaki temel kuramsal ve uygulamalı bilgilere sahip olur." },
            new() { ProgramId = program.Id, Kod = "PÇ2", Sira = 2, Aciklama = "Modern programlama dilleri ve veritabanı teknolojilerini kullanarak yazılım geliştirir." },
            new() { ProgramId = program.Id, Kod = "PÇ3", Sira = 3, Aciklama = "Algoritmik düşünme becerisiyle mesleki problemleri analiz eder ve çözüm tasarlar." },
            new() { ProgramId = program.Id, Kod = "PÇ4", Sira = 4, Aciklama = "Veri modelleme, güvenlik ve test standartlarına uygun uygulamalar üretir." },
            new() { ProgramId = program.Id, Kod = "PÇ5", Sira = 5, Aciklama = "Ekip çalışması, mesleki etik ve yaşam boyu öğrenme bilinciyle proje yürütür." }
        };
        db.ProgramCiktilari.AddRange(pcler);
        await db.SaveChangesAsync();

        // 4. Ders (Rapordaki örnek ders)
        var ders = new Ders
        {
            ProgramId = program.Id,
            OgretimElemaniId = hoca.Id,
            Kod = "BLP204",
            Ad = "Veritabanı ve Uygulama Programlama",
            AkademikYil = "2026-2027",
            Donem = "Güz",
            Kredi = 4,
            Akts = 6,
            EsikCokIyi = 85m,
            EsikYeterli = 70m,
            EsikGelistirilmeli = 50m
        };
        db.Dersler.Add(ders);
        await db.SaveChangesAsync();

        // 5. Ders Öğrenme Çıktıları (DÖÇ1–DÖÇ5 - Rapor Bölüm 5.1)
        var docler = new List<DersOgrenmeCiktisi>
        {
            new() { DersId = ders.Id, Kod = "DÖÇ1", Sira = 1, IliskiliKonu = "Temel programlama kavramları", HedefKazanimYuzdesi = 70m, Aciklama = "Bilgisayar programlamaya ilişkin temel kavramları açıklar." },
            new() { DersId = ders.Id, Kod = "DÖÇ2", Sira = 2, IliskiliKonu = "Algoritma oluşturma", HedefKazanimYuzdesi = 70m, Aciklama = "Algoritma ve akış şeması oluşturur." },
            new() { DersId = ders.Id, Kod = "DÖÇ3", Sira = 3, IliskiliKonu = "Programlama komutları", HedefKazanimYuzdesi = 70m, Aciklama = "Programlama dilinin temel komutlarını kullanır." },
            new() { DersId = ders.Id, Kod = "DÖÇ4", Sira = 4, IliskiliKonu = "Veritabanı bağlantısı", HedefKazanimYuzdesi = 70m, Aciklama = "Veritabanı bağlantısı gerçekleştirir." },
            new() { DersId = ders.Id, Kod = "DÖÇ5", Sira = 5, IliskiliKonu = "Veritabanı uygulama geliştirme", HedefKazanimYuzdesi = 70m, Aciklama = "Veritabanı işlemlerini gerçekleştiren uygulamalar geliştirir." }
        };
        db.DersOgrenmeCiktilari.AddRange(docler);
        await db.SaveChangesAsync();

        // 6. DÖÇ–PÇ İlişki Matrisi (Rapor Bölüm 5.2 birebir)
        int[,] matris =
        {
            { 3, 1, 1, 0, 0 }, // DÖÇ1
            { 2, 2, 3, 1, 0 }, // DÖÇ2
            { 1, 3, 2, 3, 0 }, // DÖÇ3
            { 1, 3, 2, 3, 0 }, // DÖÇ4
            { 1, 3, 3, 3, 1 }  // DÖÇ5
        };

        var iliskiler = new List<CiktiIliskisi>();
        for (int i = 0; i < 5; i++)
        {
            for (int j = 0; j < 5; j++)
            {
                iliskiler.Add(new CiktiIliskisi
                {
                    DocId = docler[i].Id,
                    PcId = pcler[j].Id,
                    IliskiAgirligi = matris[i, j]
                });
            }
        }
        db.CiktiIliskileri.AddRange(iliskiler);
        await db.SaveChangesAsync();

        // 7. Öğrenciler (Rapor Bölüm 6.1)
        var ogrenciler = new List<Ogrenci>
        {
            new() { DersId = ders.Id, OgrenciNo = "20261001", AdSoyad = "Öğrenci 1 — Zeynep Arslan" },
            new() { DersId = ders.Id, OgrenciNo = "20261002", AdSoyad = "Öğrenci 2 — Emre Demir" },
            new() { DersId = ders.Id, OgrenciNo = "20261003", AdSoyad = "Öğrenci 3 — Selin Yıldız" },
            new() { DersId = ders.Id, OgrenciNo = "20261004", AdSoyad = "Öğrenci 4 — Kerem Çelik" },
            new() { DersId = ders.Id, OgrenciNo = "20261005", AdSoyad = "Öğrenci 5 — Deniz Koç" }
        };
        db.Ogrenciler.AddRange(ogrenciler);
        await db.SaveChangesAsync();

        // 8. Sınav 1: Vize (Rapor Bölüm 6 & 6.1 birebir)
        var vize = new Sinav
        {
            DersId = ders.Id,
            Ad = "Güz Dönemi Vize Sınavı",
            Tur = "Vize",
            Tarih = new DateTime(2026, 11, 14),
            AkademikYil = "2026-2027",
            Donem = "Güz",
            ToplamPuan = 100m
        };
        db.Sinavlar.Add(vize);
        await db.SaveChangesAsync();

        var vizeSorulari = new List<Soru>
        {
            new() { SinavId = vize.Id, SoruNo = 1, Baslik = "Temel programlama kavramları", MaksimumPuan = 10m },
            new() { SinavId = vize.Id, SoruNo = 2, Baslik = "Akış şeması tasarımı", MaksimumPuan = 15m },
            new() { SinavId = vize.Id, SoruNo = 3, Baslik = "Algoritma & kontrol yapıları", MaksimumPuan = 20m },
            new() { SinavId = vize.Id, SoruNo = 4, Baslik = "Veritabanı bağlantısı & SQL", MaksimumPuan = 25m },
            new() { SinavId = vize.Id, SoruNo = 5, Baslik = "CRUD uygulaması geliştirme", MaksimumPuan = 30m }
        };
        db.Sorular.AddRange(vizeSorulari);
        await db.SaveChangesAsync();

        db.SoruCiktiIliskileri.AddRange(
            new SoruCiktiIliskisi { SoruId = vizeSorulari[0].Id, DocId = docler[0].Id, KatkiYuzdesi = 100m },
            new SoruCiktiIliskisi { SoruId = vizeSorulari[1].Id, DocId = docler[1].Id, KatkiYuzdesi = 100m },
            new SoruCiktiIliskisi { SoruId = vizeSorulari[2].Id, DocId = docler[1].Id, KatkiYuzdesi = 60m },
            new SoruCiktiIliskisi { SoruId = vizeSorulari[2].Id, DocId = docler[2].Id, KatkiYuzdesi = 40m },
            new SoruCiktiIliskisi { SoruId = vizeSorulari[3].Id, DocId = docler[3].Id, KatkiYuzdesi = 100m },
            new SoruCiktiIliskisi { SoruId = vizeSorulari[4].Id, DocId = docler[4].Id, KatkiYuzdesi = 100m }
        );

        decimal[,] vizePuanlari =
        {
            { 8, 12, 15, 20, 25 },
            { 5, 10, 12, 15, 20 },
            { 10, 15, 18, 25, 28 },
            { 6, 8, 10, 12, 18 },
            { 9, 13, 16, 22, 26 }
        };

        for (int o = 0; o < 5; o++)
        {
            for (int s = 0; s < 5; s++)
            {
                db.OgrenciCevaplari.Add(new OgrenciCevabi
                {
                    OgrenciId = ogrenciler[o].Id,
                    SoruId = vizeSorulari[s].Id,
                    AlinanPuan = vizePuanlari[o, s],
                    DegerlendirmeDurumu = "Degerlendirildi"
                });
            }
        }

        // 9. Sınav 2: Final (Vize-Final ve PUKÖ gelişim karşılaştırması için örnek veri)
        var finalSinavi = new Sinav
        {
            DersId = ders.Id,
            Ad = "Güz Dönemi Final Sınavı",
            Tur = "Final",
            Tarih = new DateTime(2026, 12, 15),
            AkademikYil = "2026-2027",
            Donem = "Güz",
            ToplamPuan = 100m
        };
        db.Sinavlar.Add(finalSinavi);
        await db.SaveChangesAsync();

        var finalSorulari = new List<Soru>
        {
            new() { SinavId = finalSinavi.Id, SoruNo = 1, Baslik = "Kavramsal analiz", MaksimumPuan = 10m },
            new() { SinavId = finalSinavi.Id, SoruNo = 2, Baslik = "Algoritma optimizasyonu", MaksimumPuan = 15m },
            new() { SinavId = finalSinavi.Id, SoruNo = 3, Baslik = "Döngü ve fonksiyon uygulaması", MaksimumPuan = 20m },
            new() { SinavId = finalSinavi.Id, SoruNo = 4, Baslik = "İlişkisel veritabanı bağlantısı", MaksimumPuan = 25m },
            new() { SinavId = finalSinavi.Id, SoruNo = 5, Baslik = "Uçtan uca veritabanı projesi", MaksimumPuan = 30m }
        };
        db.Sorular.AddRange(finalSorulari);
        await db.SaveChangesAsync();

        db.SoruCiktiIliskileri.AddRange(
            new SoruCiktiIliskisi { SoruId = finalSorulari[0].Id, DocId = docler[0].Id, KatkiYuzdesi = 100m },
            new SoruCiktiIliskisi { SoruId = finalSorulari[1].Id, DocId = docler[1].Id, KatkiYuzdesi = 100m },
            new SoruCiktiIliskisi { SoruId = finalSorulari[2].Id, DocId = docler[1].Id, KatkiYuzdesi = 50m },
            new SoruCiktiIliskisi { SoruId = finalSorulari[2].Id, DocId = docler[2].Id, KatkiYuzdesi = 50m },
            new SoruCiktiIliskisi { SoruId = finalSorulari[3].Id, DocId = docler[3].Id, KatkiYuzdesi = 100m },
            new SoruCiktiIliskisi { SoruId = finalSorulari[4].Id, DocId = docler[4].Id, KatkiYuzdesi = 100m }
        );

        decimal[,] finalPuanlari =
        {
            { 9, 13, 17, 22, 26 },
            { 7, 11, 15, 19, 23 },
            { 10, 15, 19, 24, 29 },
            { 7, 10, 13, 16, 21 },
            { 9, 14, 18, 23, 27 }
        };

        for (int o = 0; o < 5; o++)
        {
            for (int s = 0; s < 5; s++)
            {
                db.OgrenciCevaplari.Add(new OgrenciCevabi
                {
                    OgrenciId = ogrenciler[o].Id,
                    SoruId = finalSorulari[s].Id,
                    AlinanPuan = finalPuanlari[o, s],
                    DegerlendirmeDurumu = "Degerlendirildi"
                });
            }
        }

        // 10. Örnek PUKÖ İyileştirme Faaliyetleri (Rapor Bölüm 8.1)
        db.IyilestirmeFaaliyetleri.AddRange(
            new IyilestirmeFaaliyeti
            {
                DersId = ders.Id,
                DocId = docler[2].Id, // DÖÇ3
                IliskiliKonu = "Programlama komutları",
                FaaliyetAciklamasi = "Ek laboratuvar uygulamaları, örnek kod çözümlemeleri ve kısa alıştırmalar uygulanacak.",
                OneriKaynagi = "KuralTabanli",
                SorumluKisi = hoca.AdSoyad,
                HedefTarih = new DateTime(2026, 12, 10),
                Durum = "İzlendi",
                OncekiKazanimYuzdesi = 71.00m,
                SonrakiKazanimYuzdesi = 82.00m,
                IzlemeNotu = "Vize sonrası yapılan 2 haftalık ek lab çalışması final başarısını +11 puan artırdı."
            },
            new IyilestirmeFaaliyeti
            {
                DersId = ders.Id,
                DocId = docler[3].Id, // DÖÇ4
                IliskiliKonu = "Veritabanı bağlantısı",
                FaaliyetAciklamasi = "Uygulamalı tekrar, bağlantı hatalarını giderme etkinliği ve örnek proje çalışması.",
                OneriKaynagi = "KuralTabanli",
                SorumluKisi = hoca.AdSoyad,
                HedefTarih = new DateTime(2026, 12, 20),
                Durum = "Uygulandı",
                OncekiKazanimYuzdesi = 75.20m,
                SonrakiKazanimYuzdesi = 83.20m,
                IzlemeNotu = "Bağlantı dizesi ve hata ayıklama atölyesi tamamlandı; final sonuçları doğrulandı."
            }
        );

        await db.SaveChangesAsync();
    }
}
