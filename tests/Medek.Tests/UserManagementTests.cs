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

public class UserManagementTests : IDisposable
{
    private const string OldPass = "EskiParola123";
    private readonly MedekDbContext _db;

    public UserManagementTests()
    {
        _db = new MedekDbContext(new DbContextOptionsBuilder<MedekDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        _db.Kullanicilar.AddRange(
            new Kullanici { Id = 1, AdSoyad = "Yönetici", Eposta = "admin@x.edu", Rol = "Yonetici", ParolaOzeti = PasswordService.HashPassword(OldPass) },
            new Kullanici { Id = 2, AdSoyad = "Hoca", Eposta = "hoca@x.edu", Rol = "OgretimElemani", ParolaOzeti = PasswordService.HashPassword(OldPass) });
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();

    private static ControllerContext Ctx(int id, string role) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Role, role)], "test"))
        }
    };

    private UsersController Users(int id = 1, string role = "Yonetici") => new(_db) { ControllerContext = Ctx(id, role) };
    private AuthController Auth(int id) => new(_db, new LoginHints(false)) { ControllerContext = Ctx(id, "OgretimElemani") };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("kisa123")]
    [InlineData("          ")]
    public void Parola_kurali_kisa_ve_bos_parolayi_reddeder(string? pw) =>
        Assert.NotNull(PasswordPolicy.Validate(pw));

    [Fact]
    public void Parola_kurali_gecerli_parolayi_kabul_eder() =>
        Assert.Null(PasswordPolicy.Validate("UzunBirParola1"));

    [Fact]
    public void Damga_parola_degisince_degisir()
    {
        var a = PasswordPolicy.Stamp(PasswordService.HashPassword("ParolaBir12345"));
        var b = PasswordPolicy.Stamp(PasswordService.HashPassword("ParolaBir12345")); // tuz farklı
        Assert.NotEqual(a, b);
    }

    [Fact]
    public async Task Yonetici_yeni_hoca_ekler_parola_ozet_olarak_saklanir()
    {
        var r = await Users().Create(new CreateUserRequest("Yeni Hoca", "  Yeni@X.edu ", "OgretimElemani", "GucluParola12"));
        Assert.IsType<OkObjectResult>(r.Result);
        var saved = await _db.Kullanicilar.SingleAsync(k => k.Eposta == "yeni@x.edu");
        Assert.StartsWith("PBKDF2$", saved.ParolaOzeti);
        Assert.DoesNotContain("GucluParola12", saved.ParolaOzeti);
        Assert.True(PasswordService.VerifyPassword("GucluParola12", saved.ParolaOzeti));
    }

    [Fact]
    public async Task Ayni_eposta_buyuk_kucuk_harf_farkiyla_ikinci_kez_eklenemez()
    {
        var r = await Users().Create(new CreateUserRequest("Kopya", "HOCA@x.edu", "OgretimElemani", "GucluParola12"));
        Assert.IsType<ConflictObjectResult>(r.Result);
    }

    [Theory]
    [InlineData("Kisi", "gecersiz-eposta", "OgretimElemani", "GucluParola12")]
    [InlineData("Kisi", "a@b.edu", "Patron", "GucluParola12")]
    [InlineData("Kisi", "a@b.edu", "OgretimElemani", "kisa")]
    [InlineData("  ", "a@b.edu", "OgretimElemani", "GucluParola12")]
    public async Task Gecersiz_kullanici_istegi_reddedilir(string ad, string eposta, string rol, string parola)
    {
        var r = await Users().Create(new CreateUserRequest(ad, eposta, rol, parola));
        Assert.IsType<BadRequestObjectResult>(r.Result);
        Assert.Equal(2, await _db.Kullanicilar.CountAsync());
    }

    [Fact]
    public async Task Parola_sifirlama_ozeti_degistirir_kisa_parolayi_reddeder()
    {
        var before = (await _db.Kullanicilar.FindAsync(2))!.ParolaOzeti;
        Assert.IsType<BadRequestObjectResult>(await Users().ResetPassword(2, new ResetPasswordRequest("kisa")));
        Assert.IsType<OkObjectResult>(await Users().ResetPassword(2, new ResetPasswordRequest("YepyeniParola9")));
        var after = (await _db.Kullanicilar.FindAsync(2))!.ParolaOzeti;
        Assert.NotEqual(PasswordPolicy.Stamp(before), PasswordPolicy.Stamp(after));
        Assert.True(PasswordService.VerifyPassword("YepyeniParola9", after));
        Assert.IsType<NotFoundResult>(await Users().ResetPassword(99, new ResetPasswordRequest("YepyeniParola9")));
    }

    [Fact]
    public async Task Yonetici_kendini_silemez()
    {
        Assert.IsType<BadRequestObjectResult>(await Users(1).Delete(1));
        Assert.NotNull(await _db.Kullanicilar.FindAsync(1));
    }

    [Fact]
    public async Task Son_yonetici_baska_yonetici_tarafindan_bile_silinemez_ama_ikincisi_silinebilir()
    {
        // Tek yönetici varken (id 1): id 3 numaralı ikinci bir yönetici eklenip silinir, sonra tek kalan silinmeye çalışılır.
        _db.Kullanicilar.Add(new Kullanici { Id = 3, AdSoyad = "Y2", Eposta = "y2@x.edu", Rol = "Yonetici", ParolaOzeti = PasswordService.HashPassword(OldPass) });
        await _db.SaveChangesAsync();
        Assert.IsType<NoContentResult>(await Users(1).Delete(3));
        // Yalnızca yönetici 1 kaldı; kendisi dışında silme yolu yok, ama koruma kuralını 3 gibi bir oturumla da denemeliyiz:
        Assert.IsType<BadRequestObjectResult>(await Users(3).Delete(1));
        Assert.NotNull(await _db.Kullanicilar.FindAsync(1));
    }

    [Fact]
    public async Task Hoca_silinince_dersi_atanmamis_olur_ders_silinmez()
    {
        _db.Programlar.Add(new AkademikProgram { Id = 1, Kod = "P", ProgramAdi = "P", BolumAdi = "B" });
        _db.Dersler.Add(new Ders { Id = 5, ProgramId = 1, OgretimElemaniId = 2, Kod = "D5", Ad = "Ders" });
        await _db.SaveChangesAsync();
        // In-memory sağlayıcı da SetNull davranışını uygular (izlenen varlıklar yüklüyse)
        await _db.Dersler.LoadAsync();
        Assert.IsType<NoContentResult>(await Users().Delete(2));
        var ders = await _db.Dersler.AsNoTracking().SingleAsync(d => d.Id == 5);
        Assert.Null(ders.OgretimElemaniId);
    }

    [Fact]
    public void Kullanici_yonetimi_yalniz_yoneticiye_acik()
    {
        var attr = typeof(UsersController).GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().Single();
        Assert.Equal(CourseAccessService.AdminRole, attr.Roles);
    }

    [Theory]
    [InlineData("YanlisParola123", "YeniParola12345")]  // mevcut yanlış
    [InlineData(OldPass, "kisa")]                       // yeni kısa
    [InlineData(OldPass, OldPass)]                      // aynı parola
    public async Task Parola_degistirme_gecersiz_istekleri_reddeder(string mevcut, string yeni)
    {
        var r = await Auth(2).ChangePassword(new ChangePasswordRequest(mevcut, yeni));
        Assert.IsType<BadRequestObjectResult>(r);
        Assert.True(PasswordService.VerifyPassword(OldPass, (await _db.Kullanicilar.FindAsync(2))!.ParolaOzeti));
    }

    [Fact]
    public async Task Ders_atama_yalniz_yonetici_ve_gecerli_kullaniciya()
    {
        var attr = typeof(CoursesController).GetMethod(nameof(CoursesController.AssignInstructor))!
            .GetCustomAttributes(typeof(Microsoft.AspNetCore.Authorization.AuthorizeAttribute), true)
            .Cast<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>().Single();
        Assert.Equal(CourseAccessService.AdminRole, attr.Roles);

        _db.Programlar.Add(new AkademikProgram { Id = 1, Kod = "P", ProgramAdi = "P", BolumAdi = "B" });
        _db.Dersler.Add(new Ders { Id = 5, ProgramId = 1, Kod = "D5", Ad = "Ders" });
        await _db.SaveChangesAsync();

        var c = Courses();
        Assert.IsType<BadRequestObjectResult>(await c.AssignInstructor(5, new AssignInstructorRequest(999)));
        Assert.IsType<NotFoundResult>(await c.AssignInstructor(404, new AssignInstructorRequest(2)));
        Assert.IsType<OkObjectResult>(await c.AssignInstructor(5, new AssignInstructorRequest(2)));
        Assert.Equal(2, (await _db.Dersler.AsNoTracking().SingleAsync(d => d.Id == 5)).OgretimElemaniId);
        Assert.IsType<OkObjectResult>(await c.AssignInstructor(5, new AssignInstructorRequest(null)));
        Assert.Null((await _db.Dersler.AsNoTracking().SingleAsync(d => d.Id == 5)).OgretimElemaniId);
    }

    private CoursesController Courses()
    {
        var access = new CourseAccessService(_db);
        return (CoursesController)Activator.CreateInstance(typeof(CoursesController), _db, access)!;
    }
}
