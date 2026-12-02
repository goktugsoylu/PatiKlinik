using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [ApiController]
    [Route("api/klinik")]
    public class KlinikApiController : ControllerBase
    {
        private readonly KlinikDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public KlinikApiController(KlinikDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // 1. Veterinerleri uzmanlık, hizmet ve müsaitlik gününe göre LINQ ile filtrele
        // Örnek: GET /api/klinik/veterinerler?uzmanlik=Cerrahi&hizmetId=1&gun=Monday
        [HttpGet("veterinerler")]
        public async Task<IActionResult> VeterinerleriGetir(
            [FromQuery] string? uzmanlik = null,
            [FromQuery] int? hizmetId = null,
            [FromQuery] DayOfWeek? gun = null)
        {
            var sorgu = _db.Veterinerler
                .Where(v => v.AktifMi)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
                sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));

            if (hizmetId.HasValue)
                sorgu = sorgu.Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId.Value));

            if (gun.HasValue)
                sorgu = sorgu.Where(v => v.Musaitlikler.Any(m => m.Gun == gun.Value));

            var sonuc = await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new
                {
                    v.Id,
                    v.AdSoyad,
                    v.UzmanlikAlani,
                    Hizmetler = v.VeterinerHizmetleri.Select(vh => new
                    {
                        vh.Hizmet.Id,
                        vh.Hizmet.Ad,
                        vh.Hizmet.SureDakika,
                        vh.Hizmet.Ucret
                    }),
                    Musaitlikler = v.Musaitlikler
                        .OrderBy(m => m.Gun)
                        .ThenBy(m => m.BaslangicSaati)
                        .Select(m => new
                        {
                            Gun = m.Gun.ToString(),
                            Baslangic = m.BaslangicSaati.ToString("HH:mm"),
                            Bitis = m.BitisSaati.ToString("HH:mm")
                        })
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        // 2. Hizmetleri ücret aralığı ve süreye göre filtrele
        // Örnek: GET /api/klinik/hizmetler?maxUcret=1000&maxSure=30
        [HttpGet("hizmetler")]
        public async Task<IActionResult> HizmetleriGetir(
            [FromQuery] decimal? minUcret = null,
            [FromQuery] decimal? maxUcret = null,
            [FromQuery] int? maxSure = null)
        {
            var sorgu = _db.Hizmetler
                .Where(h => h.AktifMi)
                .AsQueryable();

            if (minUcret.HasValue)
                sorgu = sorgu.Where(h => h.Ucret >= minUcret.Value);

            if (maxUcret.HasValue)
                sorgu = sorgu.Where(h => h.Ucret <= maxUcret.Value);

            if (maxSure.HasValue)
                sorgu = sorgu.Where(h => h.SureDakika <= maxSure.Value);

            var sonuc = await sorgu
                .OrderBy(h => h.Ucret)
                .Select(h => new
                {
                    h.Id,
                    h.Ad,
                    h.Aciklama,
                    h.SureDakika,
                    h.Ucret
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        // 3. Randevuları tarih ve duruma göre filtrele (Rol ve IDOR korumalı)
        // Örnek: GET /api/klinik/randevular?durum=Bekliyor&baslangic=2026-12-01
        [Authorize]
        [HttpGet("randevular")]
        public async Task<IActionResult> RandevulariGetir(
            [FromQuery] DateTime? baslangic = null,
            [FromQuery] DateTime? bitis = null,
            [FromQuery] RandevuDurumu? durum = null)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            var sorgu = _db.Randevular.AsQueryable();

            // Rol bazlı erişim kısıtlaması
            if (User.IsInRole("Veteriner"))
            {
                var vet = await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
                if (vet == null) return Forbid();
                sorgu = sorgu.Where(r => r.VeterinerId == vet.Id);
            }
            else if (!User.IsInRole("Admin"))
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan.SahipId == kullaniciId);
            }

            if (baslangic.HasValue)
                sorgu = sorgu.Where(r => r.RandevuTarihi >= baslangic.Value);

            if (bitis.HasValue)
                sorgu = sorgu.Where(r => r.RandevuTarihi <= bitis.Value);

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            var sonuc = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .Select(r => new
                {
                    r.Id,
                    Tarih = r.RandevuTarihi.ToString("yyyy-MM-dd HH:mm"),
                    EvcilHayvan = r.EvcilHayvan.Ad,
                    Veteriner = r.Veteriner.AdSoyad,
                    Hizmet = r.Hizmet.Ad,
                    r.SureDakika,
                    r.Ucret,
                    Durum = r.Durum.ToString(),
                    r.MuayeneNotu
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        // 4. Yaklaşan veya gecikmiş aşıları listele (Rol ve IDOR korumalı)
        // Örnek: GET /api/klinik/yaklasan-asilar?gun=30
        [Authorize]
        [HttpGet("yaklasan-asilar")]
        public async Task<IActionResult> YaklasanAsilariGetir([FromQuery] int gun = 30)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            var bugun = DateOnly.FromDateTime(DateTime.Today);
            var sinirTarih = bugun.AddDays(gun);

            var sorgu = _db.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value <= sinirTarih)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
                sorgu = sorgu.Where(a => a.EvcilHayvan.SahipId == kullaniciId);

            var sonuc = await sorgu
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new
                {
                    a.Id,
                    EvcilHayvan = a.EvcilHayvan.Ad,
                    a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                    GecikmisMi = a.SonrakiDozTarihi.Value < bugun
                })
                .ToListAsync();

            return Ok(sonuc);
        }
    }
}