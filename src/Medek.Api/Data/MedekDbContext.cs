using Medek.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Medek.Api.Data;

public class MedekDbContext : DbContext
{
    public MedekDbContext(DbContextOptions<MedekDbContext> options) : base(options) { }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<AkademikProgram> Programlar => Set<AkademikProgram>();
    public DbSet<ProgramCiktisi> ProgramCiktilari => Set<ProgramCiktisi>();
    public DbSet<Ders> Dersler => Set<Ders>();
    public DbSet<DersOgrenmeCiktisi> DersOgrenmeCiktilari => Set<DersOgrenmeCiktisi>();
    public DbSet<CiktiIliskisi> CiktiIliskileri => Set<CiktiIliskisi>();
    public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
    public DbSet<Sinav> Sinavlar => Set<Sinav>();
    public DbSet<Soru> Sorular => Set<Soru>();
    public DbSet<SoruCiktiIliskisi> SoruCiktiIliskileri => Set<SoruCiktiIliskisi>();
    public DbSet<OgrenciCevabi> OgrenciCevaplari => Set<OgrenciCevabi>();
    public DbSet<AnalizSonucu> AnalizSonuclari => Set<AnalizSonucu>();
    public DbSet<IyilestirmeFaaliyeti> IyilestirmeFaaliyetleri => Set<IyilestirmeFaaliyeti>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>()
            .HasIndex(k => k.Eposta)
            .IsUnique();

        modelBuilder.Entity<ProgramCiktisi>()
            .HasIndex(p => new { p.ProgramId, p.Kod })
            .IsUnique();

        modelBuilder.Entity<DersOgrenmeCiktisi>()
            .HasIndex(d => new { d.DersId, d.Kod })
            .IsUnique();

        modelBuilder.Entity<CiktiIliskisi>()
            .HasIndex(c => new { c.DocId, c.PcId })
            .IsUnique();

        modelBuilder.Entity<Ogrenci>()
            .HasIndex(o => new { o.DersId, o.OgrenciNo })
            .IsUnique();

        modelBuilder.Entity<Soru>()
            .HasIndex(s => new { s.SinavId, s.SoruNo })
            .IsUnique();

        modelBuilder.Entity<SoruCiktiIliskisi>()
            .HasIndex(sc => new { sc.SoruId, sc.DocId })
            .IsUnique();

        modelBuilder.Entity<OgrenciCevabi>()
            .HasIndex(oc => new { oc.OgrenciId, oc.SoruId })
            .IsUnique();

        // SQL Server çoklu cascade path çakışmalarını önlemek için ilişkileri açıkça tanımla
        modelBuilder.Entity<Ders>()
            .HasOne(d => d.Program)
            .WithMany(p => p.Dersler)
            .HasForeignKey(d => d.ProgramId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Ders>()
            .HasOne(d => d.OgretimElemani)
            .WithMany(k => k.Dersler)
            .HasForeignKey(d => d.OgretimElemaniId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<CiktiIliskisi>()
            .HasOne(c => c.Doc)
            .WithMany(d => d.CiktiIliskileri)
            .HasForeignKey(c => c.DocId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CiktiIliskisi>()
            .HasOne(c => c.Pc)
            .WithMany(p => p.CiktiIliskileri)
            .HasForeignKey(c => c.PcId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SoruCiktiIliskisi>()
            .HasOne(sc => sc.Soru)
            .WithMany(s => s.SoruCiktiIliskileri)
            .HasForeignKey(sc => sc.SoruId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SoruCiktiIliskisi>()
            .HasOne(sc => sc.Doc)
            .WithMany(d => d.SoruCiktiIliskileri)
            .HasForeignKey(sc => sc.DocId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OgrenciCevabi>()
            .HasOne(oc => oc.Soru)
            .WithMany(s => s.OgrenciCevaplari)
            .HasForeignKey(oc => oc.SoruId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<OgrenciCevabi>()
            .HasOne(oc => oc.Ogrenci)
            .WithMany(o => o.Cevaplar)
            .HasForeignKey(oc => oc.OgrenciId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AnalizSonucu>()
            .HasOne(a => a.Ders)
            .WithMany(d => d.AnalizSonuclari)
            .HasForeignKey(a => a.DersId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AnalizSonucu>()
            .HasOne(a => a.Sinav)
            .WithMany(s => s.AnalizSonuclari)
            .HasForeignKey(a => a.SinavId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<IyilestirmeFaaliyeti>()
            .HasOne(i => i.Ders)
            .WithMany(d => d.IyilestirmeFaaliyetleri)
            .HasForeignKey(i => i.DersId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<IyilestirmeFaaliyeti>()
            .HasOne(i => i.Doc)
            .WithMany(d => d.IyilestirmeFaaliyetleri)
            .HasForeignKey(i => i.DocId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
