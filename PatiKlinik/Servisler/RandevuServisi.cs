using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Servisler
{
    public class RandevuServisi : IRandevuServisi
    {
        private readonly KlinikDbContext _db;

        public RandevuServisi(KlinikDbContext db)
        {
            _db = db;
        }

        public async Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            string kullaniciId,
            bool adminMi,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime randevuTarihi)
        {
            // 1. Geçmiş tarih kontrolü
            if (randevuTarihi <= DateTime.Now)
                return (false, "Geçmiş bir tarih veya saat için randevu alınamaz.", null);

            // 2. Evcil hayvan ve sahiplik (IDOR) kontrolü
            var hayvan = await _db.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
                return (false, "Seçilen evcil hayvan bulunamadı.", null);

            if (!adminMi && hayvan.SahipId != kullaniciId)
                return (false, "Sadece kendi evcil hayvanınız için randevu alabilirsiniz.", null);

            // 3. Aktif hizmet kontrolü
            var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi);
            if (hizmet == null)
                return (false, "Seçilen hizmet bulunamadı veya aktif değil.", null);

            // 4. Aktif veteriner ve hizmet yetkinliği kontrolü
            var veteriner = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetleri)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId && v.AktifMi);

            if (veteriner == null)
                return (false, "Seçilen veteriner hekim bulunamadı veya aktif değil.", null);

            if (!veteriner.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId))
                return (false, $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir.", null);

            // Randevu başlangıç ve bitiş saatleri
            var yeniBaslangic = randevuTarihi;
            var yeniBitis = randevuTarihi.AddMinutes(hizmet.SureDakika);
            var baslangicSaati = TimeOnly.FromDateTime(yeniBaslangic);
            var bitisSaati = TimeOnly.FromDateTime(yeniBitis);

            // Gece yarısını aşan randevuları engelle
            if (yeniBitis.Date != yeniBaslangic.Date)
                return (false, "Randevu süresi gün sonunu aşamaz.", null);

            // 5. Klinik çalışma saatleri kontrolü
            var klinik = await _db.KlinikBilgileri.FirstOrDefaultAsync();
            if (klinik != null)
            {
                if (baslangicSaati < klinik.AcilisSaati || bitisSaati > klinik.KapanisSaati)
                    return (false, $"Klinik çalışma saatleri ({klinik.AcilisSaati:HH:mm} - {klinik.KapanisSaati:HH:mm}) dışındasınız.", null);
            }

            // 6. Veteriner müsaitlik kontrolü
            var gun = yeniBaslangic.DayOfWeek;
            var musaitMi = veteriner.Musaitlikler.Any(m =>
                m.Gun == gun &&
                m.BaslangicSaati <= baslangicSaati &&
                m.BitisSaati >= bitisSaati);

            if (!musaitMi)
                return (false, $"{veteriner.AdSoyad} seçilen gün ve saat aralığında müsait değil.", null);

            // 7. Veteriner çakışma kontrolü (Reddedildi ve İptalEdildi hariç)
            var gununRandevulari = await _db.Randevular
                .Where(r => r.VeterinerId == veterinerId
                            && r.RandevuTarihi.Date == yeniBaslangic.Date
                            && r.Durum != RandevuDurumu.Reddedildi
                            && r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            var veterinerCakisiyor = gununRandevulari.Any(r =>
            {
                var mevcutBaslangic = r.RandevuTarihi;
                var mevcutBitis = r.RandevuTarihi.AddMinutes(r.SureDakika);
                return yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic;
            });

            if (veterinerCakisiyor)
                return (false, "Seçilen saat aralığında veteriner hekimin başka bir randevusu bulunmaktadır.", null);

            // 8. Aynı evcil hayvanın çakışan randevusu var mı?
            var hayvanRandevulari = await _db.Randevular
                .Where(r => r.EvcilHayvanId == evcilHayvanId
                            && r.RandevuTarihi.Date == yeniBaslangic.Date
                            && r.Durum != RandevuDurumu.Reddedildi
                            && r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            var hayvanCakisiyor = hayvanRandevulari.Any(r =>
            {
                var mevcutBaslangic = r.RandevuTarihi;
                var mevcutBitis = r.RandevuTarihi.AddMinutes(r.SureDakika);
                return yeniBaslangic < mevcutBitis && yeniBitis > mevcutBaslangic;
            });

            if (hayvanCakisiyor)
                return (false, $"{hayvan.Ad} için bu saat aralığında zaten başka bir randevu mevcut.", null);

            // 9. Randevuyu oluştur (o anki süre ve ücret snapshot olarak kaydedilir)
            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = yeniBaslangic,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturulmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return (true, "Randevu talebiniz oluşturuldu.", randevu);
        }

        public async Task<(bool Basarili, string Mesaj)> RandevuIptalEtAsync(
            int randevuId,
            string kullaniciId,
            bool adminMi)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
                return (false, "Randevu bulunamadı.");

            if (!adminMi && randevu.EvcilHayvan.SahipId != kullaniciId)
                return (false, "Bu randevuyu iptal etme yetkiniz yok.");

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.IptalEdildi)
                return (false, "Tamamlanmış veya zaten iptal edilmiş bir randevu iptal edilemez.");

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();

            return (true, "Randevu iptal edildi.");
        }
    }
}