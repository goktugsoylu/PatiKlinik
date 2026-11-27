using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;

namespace PatiKlinik.Veri
{
    public class KlinikDbContext : IdentityDbContext<Kullanici>
    {
        public KlinikDbContext(DbContextOptions<KlinikDbContext> options) : base(options)
        {
        }

        public DbSet<KlinikBilgisi> KlinikBilgileri => Set<KlinikBilgisi>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<VeterinerHizmet> VeterinerHizmetleri => Set<VeterinerHizmet>();
        public DbSet<VeterinerMusaitlik> VeterinerMusaitlikleri => Set<VeterinerMusaitlik>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Çoktan-çoğa (Veteriner <-> Hizmet) birleşik anahtar
            modelBuilder.Entity<VeterinerHizmet>()
                .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

            // SQL Server decimal hassasiyet tanımları
            modelBuilder.Entity<Hizmet>()
                .Property(h => h.Ucret)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Randevu>()
                .Property(r => r.Ucret)
                .HasPrecision(10, 2);

            modelBuilder.Entity<EvcilHayvan>()
                .Property(e => e.Kilo)
                .HasPrecision(5, 2);

            // Cascade çakışmasını ve geçmiş randevuların yanlışlıkla silinmesini önler
            modelBuilder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}