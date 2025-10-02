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
        b.Entity<Urun>().HasIndex(x => x.Kod).IsUnique();

        b.Entity<Depo>().HasIndex(x => x.Kod).IsUnique();

        b.Entity<StokOzet>()
            .HasIndex(x => new { x.UrunId, x.DepoId })
            .IsUnique();

        b.Entity<StokOzet>().Property(x => x.Miktar).HasPrecision(18, 2);
        b.Entity<StokOzet>().Property(x => x.OrtalamaMaliyet).HasPrecision(18, 2);

        b.Entity<StokOzet>()
            .HasOne<Urun>()
            .WithMany()
            .HasForeignKey(s => s.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<StokOzet>()
            .HasOne<Depo>()
            .WithMany()
            .HasForeignKey(s => s.DepoId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Cari>().HasIndex(x => x.Unvan);

        b.Entity<CariHareket>().Property(x => x.Tutar).HasPrecision(18, 2);
        b.Entity<CariHareket>()
            .HasOne(h => h.Cari)
            .WithMany(c => c.Hareketler)
            .HasForeignKey(h => h.CariId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<StokHareket>().Property(x => x.Miktar).HasPrecision(18, 2);
        b.Entity<StokHareket>().Property(x => x.BirimFiyat).HasPrecision(18, 2);
        b.Entity<StokHareket>().HasIndex(x => new { x.UrunId, x.DepoId, x.Tarih });
        b.Entity<StokHareket>().ToTable(tb =>
        {
            tb.HasCheckConstraint("CK_StokHareket_IslemTuru", @"(""IslemTuru"" = 'Giris' OR ""IslemTuru"" = 'Cikis')");
            tb.HasCheckConstraint("CK_StokHareket_Miktar", @"""Miktar"" > 0");
        });

        b.Entity<StokHareket>()
            .HasOne<Depo>()
            .WithMany()
            .HasForeignKey(x => x.DepoId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<StokHareket>()
            .HasOne<Urun>()
            .WithMany()
            .HasForeignKey(x => x.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Belge>().HasIndex(x => x.No).IsUnique();
        b.Entity<Belge>().Property(x => x.ToplamTutar).HasPrecision(18, 2);
        b.Entity<Belge>()
            .HasMany(x => x.Satirlar)
            .WithOne(x => x.Belge)
            .HasForeignKey(x => x.BelgeId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<BelgeSatir>().Property(x => x.Miktar).HasPrecision(18, 2);
        b.Entity<BelgeSatir>().Property(x => x.BirimFiyat).HasPrecision(18, 2);
        b.Entity<BelgeSatir>().Property(x => x.Tutar).HasPrecision(18, 2);
        b.Entity<BelgeSatir>().HasIndex(x => new { x.BelgeId, x.UrunId, x.DepoId });

        b.Entity<BelgeSatir>()
            .HasOne(x => x.Urun)
            .WithMany()
            .HasForeignKey(x => x.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<BelgeSatir>()
            .HasOne(x => x.Depo)
            .WithMany()
            .HasForeignKey(x => x.DepoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}