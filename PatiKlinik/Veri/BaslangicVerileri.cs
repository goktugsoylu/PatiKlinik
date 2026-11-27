using Microsoft.AspNetCore.Identity;
using PatiKlinik.Models.Varliklar;

namespace PatiKlinik.Veri
{
    public static class BaslangicVerileri
    {
        public static async Task OlusturAsync(IServiceProvider serviceProvider)
        {
            var rolYoneticisi = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var kullaniciYoneticisi = serviceProvider.GetRequiredService<UserManager<Kullanici>>();
            var db = serviceProvider.GetRequiredService<KlinikDbContext>();

            // 1. Roller
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }

            // 2. Hazır Admin Hesabı
            const string adminEposta = "b241210386@sakarya.edu.tr";
            var admin = await kullaniciYoneticisi.FindByEmailAsync(adminEposta);
            if (admin == null)
            {
                admin = new Kullanici
                {
                    UserName = adminEposta,
                    Email = adminEposta,
                    AdSoyad = "Sistem Yöneticisi",
                    EmailConfirmed = true
                };

                var sonuc = await kullaniciYoneticisi.CreateAsync(admin, "sau");
                if (sonuc.Succeeded)
                    await kullaniciYoneticisi.AddToRoleAsync(admin, "Admin");
            }

            // 3. Varsayılan Klinik Bilgisi (Tek klinik)
            if (!db.KlinikBilgileri.Any())
            {
                db.KlinikBilgileri.Add(new KlinikBilgisi
                {
                    Ad = "PatiKlinik Veteriner Kliniği",
                    Adres = "Serdivan, Sakarya",
                    Telefon = "0264 000 00 00",
                    AcilisSaati = new TimeOnly(9, 0),
                    KapanisSaati = new TimeOnly(18, 0)
                });
                await db.SaveChangesAsync();
            }
        }
    }
}