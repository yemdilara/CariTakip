
using CariTakip.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CariTakip.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Depo> Depolar => Set<Depo>();
    public DbSet<StokOzet> StokOzetler => Set<StokOzet>();
    public DbSet<Cari> Cariler => Set<Cari>();
    public DbSet<CariHareket> CariHareketler => Set<CariHareket>();
    public DbSet<StokHareket> StokHareketler => Set<StokHareket>();
    public DbSet<Belge> Belgeler => Set<Belge>();
    public DbSet<BelgeSatir> BelgeSatirlar => Set<BelgeSatir>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        ConfigureUrun(b);
        ConfigureDepo(b);
        ConfigureCari(b);
        ConfigureStokOzet(b);
        ConfigureCariHareket(b);
        ConfigureStokHareket(b);
        ConfigureBelge(b);
        ConfigureBelgeSatir(b);

        // Performance indexes
        AddPerformanceIndexes(b);
    }

    private static void ConfigureUrun(ModelBuilder b)
    {
        b.Entity<Urun>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Kod).IsUnique();
            entity.HasIndex(x => x.Barkod).HasFilter("\"Barkod\" IS NOT NULL");
            entity.HasIndex(x => x.Aktif);
            entity.HasIndex(x => x.CreatedAt);

            entity.Property(x => x.Kod).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Ad).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Barkod).HasMaxLength(100);
            entity.Property(x => x.Birim).HasMaxLength(20).IsRequired();
        });
    }

    private static void ConfigureDepo(ModelBuilder b)
    {
        b.Entity<Depo>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Kod).IsUnique();

            entity.Property(x => x.Kod).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Ad).HasMaxLength(200).IsRequired();
        });
    }

    private static void ConfigureCari(ModelBuilder b)
    {
        b.Entity<Cari>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Unvan);
            entity.HasIndex(x => x.VergiNo).HasFilter("\"VergiNo\" IS NOT NULL");
            entity.HasIndex(x => x.Email).HasFilter("\"Email\" IS NOT NULL");

            entity.Property(x => x.Unvan).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Telefon).HasMaxLength(20);
            entity.Property(x => x.Email).HasMaxLength(100);
            entity.Property(x => x.VergiNo).HasMaxLength(20);
            entity.Property(x => x.Adres).HasMaxLength(500);
        });
    }

    private static void ConfigureStokOzet(ModelBuilder b)
    {
        b.Entity<StokOzet>(entity =>
        {
            entity.HasKey(x => x.Id);

            // FIXED: Composite unique index for UrunId + DepoId
            entity.HasIndex(x => new { x.UrunId, x.DepoId }).IsUnique();

            entity.Property(x => x.Miktar).HasPrecision(18, 4);
            entity.Property(x => x.OrtalamaMaliyet).HasPrecision(18, 4);

            // FIXED: Proper foreign key relationships WITHOUT navigation properties to avoid EF confusion
            entity.HasOne<Urun>()
                .WithMany()
                .HasForeignKey(s => s.UrunId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Depo>()
                .WithMany()
                .HasForeignKey(s => s.DepoId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureCariHareket(ModelBuilder b)
    {
        b.Entity<CariHareket>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.CariId, x.Tarih });
            entity.HasIndex(x => x.Tarih);
            entity.HasIndex(x => x.IslemTuru);

            entity.Property(x => x.Tutar).HasPrecision(18, 4);
            entity.Property(x => x.IslemTuru).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Aciklama).HasMaxLength(500);

            // FIXED: Proper relationship with Cari
            entity.HasOne(h => h.Cari)
                .WithMany(c => c.Hareketler)
                .HasForeignKey(h => h.CariId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(tb =>
            {
                tb.HasCheckConstraint("CK_CariHareket_IslemTuru",
                    @"(""IslemTuru"" = 'Borç' OR ""IslemTuru"" = 'Alacak')");
                tb.HasCheckConstraint("CK_CariHareket_Tutar", @"""Tutar"" > 0");
            });
        });
    }

    private static void ConfigureStokHareket(ModelBuilder b)
    {
        b.Entity<StokHareket>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.UrunId, x.DepoId, x.Tarih });
            entity.HasIndex(x => x.Tarih);
            entity.HasIndex(x => x.IslemTuru);

            entity.Property(x => x.Miktar).HasPrecision(18, 4);
            entity.Property(x => x.BirimFiyat).HasPrecision(18, 4);
            entity.Property(x => x.IslemTuru).HasMaxLength(20).IsRequired();
            entity.Property(x => x.Aciklama).HasMaxLength(500);

            // FIXED: Foreign keys without confusing navigation properties
            entity.HasOne<Urun>()
                .WithMany()
                .HasForeignKey(x => x.UrunId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Depo>()
                .WithMany()
                .HasForeignKey(x => x.DepoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(tb =>
            {
                tb.HasCheckConstraint("CK_StokHareket_IslemTuru",
                    @"(""IslemTuru"" = 'Giris' OR ""IslemTuru"" = 'Cikis')");
                tb.HasCheckConstraint("CK_StokHareket_Miktar", @"""Miktar"" > 0");
            });
        });
    }

    private static void ConfigureBelge(ModelBuilder b)
    {
        b.Entity<Belge>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.No).IsUnique();
            entity.HasIndex(x => new { x.CariId, x.Tarih });
            entity.HasIndex(x => x.Tarih);
            entity.HasIndex(x => x.BelgeTuru);

            entity.Property(x => x.No).HasMaxLength(50).IsRequired();
            entity.Property(x => x.BelgeTuru).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ToplamTutar).HasPrecision(18, 4);
            entity.Property(x => x.Aciklama).HasMaxLength(500);

            // FIXED: Proper one-to-many relationship with BelgeSatir
            entity.HasMany(x => x.Satirlar)
                .WithOne(x => x.Belge)
                .HasForeignKey(x => x.BelgeId)
                .OnDelete(DeleteBehavior.Cascade);

            // FIXED: Foreign key to Cari without navigation property to avoid confusion
            entity.HasOne<Cari>()
                .WithMany()
                .HasForeignKey(x => x.CariId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(tb =>
            {
                tb.HasCheckConstraint("CK_Belge_BelgeTuru",
                    @"(""BelgeTuru"" = 'Satis' OR ""BelgeTuru"" = 'Alis')");
                tb.HasCheckConstraint("CK_Belge_ToplamTutar", @"""ToplamTutar"" >= 0");
            });
        });
    }

    private static void ConfigureBelgeSatir(ModelBuilder b)
    {
        b.Entity<BelgeSatir>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.BelgeId, x.UrunId, x.DepoId });
            entity.HasIndex(x => x.UrunId);
            entity.HasIndex(x => x.DepoId);

            entity.Property(x => x.Miktar).HasPrecision(18, 4);
            entity.Property(x => x.BirimFiyat).HasPrecision(18, 4);
            entity.Property(x => x.Tutar).HasPrecision(18, 4);

            // FIXED: Clean navigation properties - only the ones we need
            entity.HasOne(x => x.Belge)
                .WithMany(b => b.Satirlar)
                .HasForeignKey(x => x.BelgeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Urun)
                .WithMany()
                .HasForeignKey(x => x.UrunId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Depo)
                .WithMany()
                .HasForeignKey(x => x.DepoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(tb =>
            {
                tb.HasCheckConstraint("CK_BelgeSatir_Miktar", @"""Miktar"" > 0");
                tb.HasCheckConstraint("CK_BelgeSatir_BirimFiyat", @"""BirimFiyat"" > 0");
                tb.HasCheckConstraint("CK_BelgeSatir_Tutar", @"""Tutar"" > 0");
            });
        });
    }

    private static void AddPerformanceIndexes(ModelBuilder b)
    {
        // Composite indexes for better query performance
        b.Entity<CariHareket>()
            .HasIndex(x => new { x.Tarih, x.IslemTuru, x.CariId })
            .HasDatabaseName("IX_CariHareket_Performance");

        b.Entity<StokHareket>()
            .HasIndex(x => new { x.Tarih, x.IslemTuru, x.UrunId, x.DepoId })
            .HasDatabaseName("IX_StokHareket_Performance");

        b.Entity<BelgeSatir>()
            .HasIndex(x => new { x.UrunId, x.DepoId, x.BelgeId })
            .HasDatabaseName("IX_BelgeSatir_Performance");
    }
}