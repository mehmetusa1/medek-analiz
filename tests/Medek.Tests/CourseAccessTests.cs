using System.Security.Claims;
using Medek.Api.Data;
using Medek.Api.Models;
using Medek.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Medek.Tests;

public class CourseAccessTests : IDisposable
{
    private readonly MedekDbContext _db;
    private readonly CourseAccessService _access;

    // Hoca A (id 10) -> ders 1, sınav 1, DÖÇ 1, öğrenci 1, iyileştirme 1
    // Hoca B (id 20) -> ders 2, sınav 2, DÖÇ 2, öğrenci 2, iyileştirme 2
    public CourseAccessTests()
    {
        var options = new DbContextOptionsBuilder<MedekDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new MedekDbContext(options);
        _access = new CourseAccessService(_db);

        var program = new AkademikProgram { Id = 1, Kod = "P", ProgramAdi = "P", BolumAdi = "B" };
        _db.Programlar.Add(program);
        foreach (var (dersId, hocaId) in new[] { (1, 10), (2, 20) })
        {
            _db.Dersler.Add(new Ders { Id = dersId, ProgramId = 1, OgretimElemaniId = hocaId, Kod = $"D{dersId}", Ad = "Ders" });
            _db.Sinavlar.Add(new Sinav { Id = dersId, DersId = dersId, Ad = "Vize" });
            _db.DersOgrenmeCiktilari.Add(new DersOgrenmeCiktisi { Id = dersId, DersId = dersId, Kod = "DÖÇ1", Aciklama = "a" });
            _db.Ogrenciler.Add(new Ogrenci { Id = dersId, DersId = dersId, OgrenciNo = "1", AdSoyad = "Ö" });
            _db.IyilestirmeFaaliyetleri.Add(new IyilestirmeFaaliyeti
            {
                Id = dersId, DersId = dersId, DocId = dersId, IliskiliKonu = "k", FaaliyetAciklamasi = "f"
            });
        }
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private static ClaimsPrincipal User(int id, string role) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Role, role)],
        "test"));

    private static ClaimsPrincipal HocaA => User(10, "OgretimElemani");
    private static ClaimsPrincipal Admin => User(1, "Yonetici");

    [Fact]
    public async Task Hoca_kendi_dersinin_her_kaydina_erisir()
    {
        Assert.True(await _access.CanAccessCourseAsync(HocaA, 1));
        Assert.True(await _access.CanAccessExamAsync(HocaA, 1));
        Assert.True(await _access.CanAccessDocAsync(HocaA, 1));
        Assert.True(await _access.CanAccessStudentAsync(HocaA, 1));
        Assert.True(await _access.CanAccessImprovementAsync(HocaA, 1));
    }

    [Fact]
    public async Task Hoca_baskasinin_dersine_ve_kayitlarina_erisemez()
    {
        Assert.False(await _access.CanAccessCourseAsync(HocaA, 2));
        Assert.False(await _access.CanAccessExamAsync(HocaA, 2));
        Assert.False(await _access.CanAccessDocAsync(HocaA, 2));
        Assert.False(await _access.CanAccessStudentAsync(HocaA, 2));
        Assert.False(await _access.CanAccessImprovementAsync(HocaA, 2));
    }

    [Fact]
    public async Task Olmayan_kayit_hocaya_erisilemez_gorunur()
    {
        Assert.False(await _access.CanAccessCourseAsync(HocaA, 999));
        Assert.False(await _access.CanAccessExamAsync(HocaA, 999));
    }

    [Fact]
    public async Task Yonetici_her_derse_erisir()
    {
        foreach (var id in new[] { 1, 2 })
        {
            Assert.True(await _access.CanAccessCourseAsync(Admin, id));
            Assert.True(await _access.CanAccessExamAsync(Admin, id));
            Assert.True(await _access.CanAccessDocAsync(Admin, id));
            Assert.True(await _access.CanAccessStudentAsync(Admin, id));
            Assert.True(await _access.CanAccessImprovementAsync(Admin, id));
        }
    }

    [Fact]
    public async Task Ders_listesi_hocada_yalniz_kendi_derslerini_icerir()
    {
        var hocaDersleri = await _access.VisibleCourses(HocaA).Select(d => d.Id).ToListAsync();
        Assert.Equal([1], hocaDersleri);

        var yoneticiDersleri = await _access.VisibleCourses(Admin).Select(d => d.Id).OrderBy(i => i).ToListAsync();
        Assert.Equal([1, 2], yoneticiDersleri);
    }

    [Fact]
    public async Task Kimlik_bilgisi_olmayan_kullanici_hicbir_derse_erisemez()
    {
        var kimliksiz = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "OgretimElemani")], "test"));
        Assert.False(await _access.CanAccessCourseAsync(kimliksiz, 1));
        Assert.Empty(await _access.VisibleCourses(kimliksiz).ToListAsync());
    }

    [Fact]
    public async Task Atanmamis_ders_hocaya_gorunmez()
    {
        _db.Dersler.Add(new Ders { Id = 3, ProgramId = 1, OgretimElemaniId = null, Kod = "D3", Ad = "Sahipsiz" });
        await _db.SaveChangesAsync();
        Assert.False(await _access.CanAccessCourseAsync(HocaA, 3));
        Assert.True(await _access.CanAccessCourseAsync(Admin, 3));
    }
}

public class DbSeederTests
{
    private static MedekDbContext NewDb() => new(new DbContextOptionsBuilder<MedekDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData(null, "yeterince-uzun-parola")]
    [InlineData("yeterince-uzun-parola", null)]
    [InlineData("", "yeterince-uzun-parola")]
    [InlineData("kisa", "yeterince-uzun-parola")]
    public async Task Parola_eksik_ya_da_kisaysa_ornek_hesaplar_olusturulmaz(string? admin, string? hoca)
    {
        await using var db = NewDb();
        await Assert.ThrowsAsync<SeedConfigurationException>(() => DbSeeder.SeedAsync(db, new SeedOptions(admin, hoca)));
        Assert.Empty(db.Kullanicilar);
    }

    [Fact]
    public async Task Verilen_parolalar_kullanilir_ve_sabit_deneme_parolasi_gecmez()
    {
        await using var db = NewDb();
        await DbSeeder.SeedAsync(db, new SeedOptions("Yonetici-parolasi-1", "Hoca-parolasi-22"));

        var admin = await db.Kullanicilar.SingleAsync(k => k.Rol == "Yonetici");
        var hoca = await db.Kullanicilar.SingleAsync(k => k.Rol == "OgretimElemani");
        Assert.True(PasswordService.VerifyPassword("Yonetici-parolasi-1", admin.ParolaOzeti));
        Assert.True(PasswordService.VerifyPassword("Hoca-parolasi-22", hoca.ParolaOzeti));
        Assert.False(PasswordService.VerifyPassword("Medek2026!", admin.ParolaOzeti));
        Assert.False(PasswordService.VerifyPassword("Medek2026!", hoca.ParolaOzeti));
    }

    [Fact]
    public async Task Kullanici_varsa_parola_ayari_gerekmez()
    {
        await using var db = NewDb();
        await DbSeeder.SeedAsync(db, new SeedOptions("Yonetici-parolasi-1", "Hoca-parolasi-22"));
        await DbSeeder.SeedAsync(db, new SeedOptions(null, null)); // ikinci açılış: hata vermemeli
        Assert.Equal(2, await db.Kullanicilar.CountAsync());
    }
}
