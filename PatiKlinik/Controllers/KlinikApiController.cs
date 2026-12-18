using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Dto;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Servisler;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [ApiController]
    [Route("api/klinik")]
    public class KlinikApiController : ControllerBase
    {
        private readonly KlinikDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly IRandevuServisi _randevuServisi;

        public KlinikApiController(
            KlinikDbContext db,
            UserManager<Kullanici> kullaniciYoneticisi,
            IRandevuServisi randevuServisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _randevuServisi = randevuServisi;
        }

        // GET /api/klinik/veterinerler (200 OK)
        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir(
            [FromQuery] string? uzmanlik = null,
            [FromQuery] int? hizmetId = null,
            [FromQuery] DayOfWeek? gun = null)
        {
            var sorgu = _db.Veterinerler.Where(v => v.AktifMi).AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
                sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzmanlik));

            if (hizmetId.HasValue)
                sorgu = sorgu.Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId.Value));

            if (gun.HasValue)
                sorgu = sorgu.Where(v => v.Musaitlikler.Any(m => m.Gun == gun.Value));

            var sonuc = await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Hizmetler = v.VeterinerHizmetleri.Select(vh => new HizmetDto
                    {
                        Id = vh.Hizmet.Id,
                        Ad = vh.Hizmet.Ad,
                        Aciklama = vh.Hizmet.Aciklama,
                        SureDakika = vh.Hizmet.SureDakika,
                        Ucret = vh.Hizmet.Ucret
                    }).ToList(),
                    Musaitlikler = v.Musaitlikler
                        .OrderBy(m => m.Gun)
                        .ThenBy(m => m.BaslangicSaati)
                        .Select(m => new MusaitlikDto
                        {
                            Gun = m.Gun.ToString(),
                            Baslangic = m.BaslangicSaati.ToString("HH:mm"),
                            Bitis = m.BitisSaati.ToString("HH:mm")
                        }).ToList()
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        // GET /api/klinik/hizmetler (200 OK, 400 BadRequest)
        [HttpGet("hizmetler")]
        public async Task<ActionResult<List<HizmetDto>>> HizmetleriGetir(
            [FromQuery] decimal? minUcret = null,
            [FromQuery] decimal? maxUcret = null,
            [FromQuery] int? maxSure = null)
        {
            if (minUcret.HasValue && maxUcret.HasValue && minUcret > maxUcret)
                return BadRequest(new { Hata = "minUcret, maxUcret değerinden büyük olamaz." });

            var sorgu = _db.Hizmetler.Where(h => h.AktifMi).AsQueryable();

            if (minUcret.HasValue)
                sorgu = sorgu.Where(h => h.Ucret >= minUcret.Value);

            if (maxUcret.HasValue)
                sorgu = sorgu.Where(h => h.Ucret <= maxUcret.Value);

            if (maxSure.HasValue)
                sorgu = sorgu.Where(h => h.SureDakika <= maxSure.Value);

            var sonuc = await sorgu
                .OrderBy(h => h.Ucret)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    Aciklama = h.Aciklama,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        // GET /api/klinik/randevular (200 OK)
        [Authorize]
        [HttpGet("randevular")]
        public async Task<ActionResult<List<RandevuDto>>> RandevulariGetir(
            [FromQuery] DateTime? baslangic = null,
            [FromQuery] DateTime? bitis = null,
            [FromQuery] RandevuDurumu? durum = null)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            var sorgu = _db.Randevular.AsQueryable();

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
                .Select(r => new RandevuDto
                {
                    Id = r.Id,
                    Tarih = r.RandevuTarihi.ToString("yyyy-MM-dd HH:mm"),
                    EvcilHayvan = r.EvcilHayvan.Ad,
                    Veteriner = r.Veteriner.AdSoyad,
                    Hizmet = r.Hizmet.Ad,
                    SureDakika = r.SureDakika,
                    Ucret = r.Ucret,
                    Durum = r.Durum.ToString(),
                    MuayeneNotu = r.MuayeneNotu
                })
                .ToListAsync();

            return Ok(sonuc);
        }

        // GET /api/klinik/randevular/{id} (200 OK, 403 Forbid, 404 NotFound)
        [Authorize]
        [HttpGet("randevular/{id:int}")]
        public async Task<ActionResult<RandevuDto>> RandevuDetayGetir(int id)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return NotFound(new { Hata = $"{id} numaralı randevu bulunamadı." });

            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            if (!User.IsInRole("Admin") && randevu.EvcilHayvan.SahipId != kullaniciId)
            {
                if (!User.IsInRole("Veteriner") || randevu.Veteriner.KullaniciId != kullaniciId)
                    return Forbid();
            }

            return Ok(new RandevuDto
            {
                Id = randevu.Id,
                Tarih = randevu.RandevuTarihi.ToString("yyyy-MM-dd HH:mm"),
                EvcilHayvan = randevu.EvcilHayvan.Ad,
                Veteriner = randevu.Veteriner.AdSoyad,
                Hizmet = randevu.Hizmet.Ad,
                SureDakika = randevu.SureDakika,
                Ucret = randevu.Ucret,
                Durum = randevu.Durum.ToString(),
                MuayeneNotu = randevu.MuayeneNotu
            });
        }

        // POST /api/klinik/randevular (201 Created, 400 BadRequest)
        [Authorize]
        [HttpPost("randevular")]
        public async Task<IActionResult> RandevuOlustur([FromBody] RandevuOlusturIstekDto istek)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var kullaniciId = _kullaniciYoneticisi.GetUserId(User)!;
            var adminMi = User.IsInRole("Admin");

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId,
                adminMi,
                istek.EvcilHayvanId,
                istek.VeterinerId,
                istek.HizmetId,
                istek.RandevuTarihi);

            if (!sonuc.Basarili)
                return BadRequest(new { Hata = sonuc.Mesaj });

            var olusan = sonuc.Randevu!;
            return CreatedAtAction(
                nameof(RandevuDetayGetir),
                new { id = olusan.Id },
                new { olusan.Id, Mesaj = sonuc.Mesaj, Durum = olusan.Durum.ToString() });
        }

        // GET /api/klinik/yaklasan-asilar?gun=30 (200 OK, 400 BadRequest)
        [Authorize]
        [HttpGet("yaklasan-asilar")]
        public async Task<ActionResult<List<AsiDto>>> YaklasanAsilariGetir([FromQuery] int gun = 30)
        {
            if (gun < 1 || gun > 365)
                return BadRequest(new { Hata = "gun parametresi 1 ile 365 arasında olmalıdır." });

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
                .Select(a => new AsiDto
                {
                    Id = a.Id,
                    EvcilHayvan = a.EvcilHayvan.Ad,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi!.Value.ToString("yyyy-MM-dd"),
                    GecikmisMi = a.SonrakiDozTarihi.Value < bugun
                })
                .ToListAsync();

            return Ok(sonuc);
        }
    }
}