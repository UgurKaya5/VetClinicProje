using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models.Entities;

namespace VetKlinik.Web.Data;

/// <summary>
/// Uygulamanın birincil EF Core veritabanı bağlamı (SQLite + Identity).
/// </summary>
public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();
    public DbSet<McpErisimAnahtari> McpErisimAnahtarlari => Set<McpErisimAnahtari>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CalismaSaati>(entity =>
        {
            entity.HasIndex(x => x.Gun).IsUnique();
        });

        builder.Entity<Hizmet>(entity =>
        {
            entity.Property(x => x.Ucret).HasColumnType("decimal(10,2)");
        });

        builder.Entity<UzmanlikAlani>(entity =>
        {
            entity.HasIndex(x => x.Ad).IsUnique();
        });

        builder.Entity<Veteriner>(entity =>
        {
            entity.HasOne(x => x.Kullanici)
                .WithOne(u => u.VeterinerProfili)
                .HasForeignKey<Veteriner>(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(x => x.KullaniciId).IsUnique();

            entity.HasMany(x => x.Hizmetler)
                .WithMany(h => h.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerHizmetler"));

            entity.HasMany(x => x.UzmanlikAlanlari)
                .WithMany(u => u.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerUzmanliklar"));
        });

        builder.Entity<Musaitlik>(entity =>
        {
            entity.HasOne(x => x.Veteriner)
                .WithMany(v => v.Musaitlikler)
                .HasForeignKey(x => x.VeterinerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<EvcilHayvan>(entity =>
        {
            entity.Property(x => x.Kilo).HasColumnType("decimal(5,2)");

            entity.HasOne(x => x.Sahip)
                .WithMany(u => u.EvcilHayvanlar)
                .HasForeignKey(x => x.SahipId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AsiKaydi>(entity =>
        {
            entity.HasOne(x => x.EvcilHayvan)
                .WithMany(h => h.AsiKayitlari)
                .HasForeignKey(x => x.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Randevu>(entity =>
        {
            entity.Property(x => x.Ucret).HasColumnType("decimal(10,2)");

            // Randevusu olan hayvan, hekim veya hizmet doğrudan silinemez (geçmiş kayıt bütünlüğü korunur).
            entity.HasOne(x => x.EvcilHayvan)
                .WithMany(h => h.Randevular)
                .HasForeignKey(x => x.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(x => x.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(x => x.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.VeterinerId, x.Baslangic });
            entity.HasIndex(x => new { x.EvcilHayvanId, x.Baslangic });
        });

        builder.Entity<MuayeneNotu>(entity =>
        {
            entity.HasOne(x => x.Randevu)
                .WithOne(r => r.MuayeneNotu)
                .HasForeignKey<MuayeneNotu>(x => x.RandevuId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.RandevuId).IsUnique();
        });

        builder.Entity<McpErisimAnahtari>(entity =>
        {
            entity.HasOne(x => x.Kullanici)
                .WithMany(u => u.McpErisimAnahtarlari)
                .HasForeignKey(x => x.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.TokenHash).IsUnique();
        });
    }
}
