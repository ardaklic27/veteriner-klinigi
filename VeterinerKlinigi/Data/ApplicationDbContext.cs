using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models.Entities;

namespace VeterinerKlinigi.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<CalismaSaati> CalismaSaatleri => Set<CalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // SQLite decimal üzerinde SUM / ORDER BY yapamaz, bu yüzden double saklanır.
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CalismaSaati>()
            .HasIndex(c => new { c.KlinikId, c.Gun })
            .IsUnique();

        builder.Entity<Uzmanlik>()
            .HasIndex(u => u.Ad)
            .IsUnique();

        builder.Entity<Veteriner>(e =>
        {
            e.HasMany(v => v.Uzmanliklar)
             .WithMany(u => u.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerUzmanliklar"));

            e.HasMany(v => v.Hizmetler)
             .WithMany(h => h.Veterinerler)
             .UsingEntity(j => j.ToTable("VeterinerHizmetler"));

            e.HasOne(v => v.Kullanici)
             .WithMany()
             .HasForeignKey(v => v.KullaniciId)
             .OnDelete(DeleteBehavior.SetNull);

            e.HasIndex(v => v.KullaniciId).IsUnique();
        });

        builder.Entity<EvcilHayvan>()
            .HasOne(h => h.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(h => h.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Randevu>(e =>
        {
            e.Property(r => r.Durum).HasConversion<string>().HasMaxLength(20);

            e.HasOne(r => r.Veteriner)
             .WithMany(v => v.Randevular)
             .HasForeignKey(r => r.VeterinerId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.Hizmet)
             .WithMany()
             .HasForeignKey(r => r.HizmetId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(r => r.EvcilHayvan)
             .WithMany(h => h.Randevular)
             .HasForeignKey(r => r.EvcilHayvanId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(r => r.MuayeneNotu)
             .WithOne(m => m.Randevu)
             .HasForeignKey<MuayeneNotu>(m => m.RandevuId);

            e.HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });
        });
    }
}