using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.GorunumModelleri;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Servisler;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private readonly KlinikDbContext _db;
        private readonly IRandevuServisi _randevuServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public RandevularController(
            KlinikDbContext db,
            IRandevuServisi randevuServisi,
            UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string MevcutKullaniciId() => _kullaniciYoneticisi.GetUserId(User)!;

        public async Task<IActionResult> Index()
        {
            var kullaniciId = MevcutKullaniciId();
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
                sorgu = sorgu.Where(r => r.EvcilHayvan.SahipId == kullaniciId);

            var liste = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            return View(liste);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur()
        {
            await SecenekleriYukleAsync();
            return View(new RandevuOlusturmaModeli());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(RandevuOlusturmaModeli model)
        {
            if (!ModelState.IsValid)
            {
                await SecenekleriYukleAsync();
                return View(model);
            }

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                MevcutKullaniciId(),
                User.IsInRole("Admin"),
                model.EvcilHayvanId,
                model.VeterinerId,
                model.HizmetId,
                model.RandevuTarihi);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                await SecenekleriYukleAsync();
                return View(model);
            }

            TempData["Mesaj"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IptalEt(int id)
        {
            var sonuc = await _randevuServisi.RandevuIptalEtAsync(
                id,
                MevcutKullaniciId(),
                User.IsInRole("Admin"));

            if (sonuc.Basarili)
                TempData["Mesaj"] = sonuc.Mesaj;
            else
                TempData["Hata"] = sonuc.Mesaj;

            return RedirectToAction(nameof(Index));
        }

        private async Task SecenekleriYukleAsync()
        {
            var kullaniciId = MevcutKullaniciId();
            var hayvanSorgu = _db.EvcilHayvanlar.AsQueryable();

            if (!User.IsInRole("Admin"))
                hayvanSorgu = hayvanSorgu.Where(h => h.SahipId == kullaniciId);

            ViewBag.Hayvanlar = await hayvanSorgu.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = await _db.Hizmetler.Where(h => h.AktifMi).OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Veterinerler = await _db.Veterinerler.Where(v => v.AktifMi).OrderBy(v => v.AdSoyad).ToListAsync();
        }
    }
}