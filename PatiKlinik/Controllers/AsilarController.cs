using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize]
    public class AsilarController : Controller
    {
        private readonly KlinikDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public AsilarController(KlinikDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private bool ErisimYetkisiVarMi(EvcilHayvan hayvan) =>
            hayvan.SahipId == _kullaniciYoneticisi.GetUserId(User) ||
            User.IsInRole("Admin") ||
            User.IsInRole("Veteriner");

        public async Task<IActionResult> Index(int hayvanId)
        {
            var hayvan = await _db.EvcilHayvanlar
                .Include(h => h.AsiKayitlari)
                .FirstOrDefaultAsync(h => h.Id == hayvanId);

            if (hayvan == null) return NotFound();
            if (!ErisimYetkisiVarMi(hayvan)) return Forbid(); // IDOR koruması

            hayvan.AsiKayitlari = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .ToList();

            return View(hayvan);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle(int hayvanId)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(hayvanId);
            if (hayvan == null) return NotFound();
            if (!ErisimYetkisiVarMi(hayvan)) return Forbid();

            ViewBag.HayvanAdi = hayvan.Ad;
            return View(new AsiKaydi
            {
                EvcilHayvanId = hayvanId,
                YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(AsiKaydi model)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(model.EvcilHayvanId);
            if (hayvan == null) return NotFound();
            if (!ErisimYetkisiVarMi(hayvan)) return Forbid();

            ModelState.Remove(nameof(model.EvcilHayvan));
            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi <= model.YapildigiTarih)
                ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = hayvan.Ad;
                return View(model);
            }

            _db.AsiKayitlari.Add(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı eklendi.";
            return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null) return NotFound();
            if (!ErisimYetkisiVarMi(asi.EvcilHayvan)) return Forbid();

            ViewBag.HayvanAdi = asi.EvcilHayvan.Ad;
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(AsiKaydi model)
        {
            var mevcut = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == model.Id);
            if (mevcut == null) return NotFound();
            if (!ErisimYetkisiVarMi(mevcut.EvcilHayvan)) return Forbid();

            ModelState.Remove(nameof(model.EvcilHayvan));
            if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi <= model.YapildigiTarih)
                ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten sonra olmalıdır.");

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = mevcut.EvcilHayvan.Ad;
                return View(model);
            }

            mevcut.AsiAdi = model.AsiAdi;
            mevcut.YapildigiTarih = model.YapildigiTarih;
            mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi;
            mevcut.Notlar = model.Notlar;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index), new { hayvanId = mevcut.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var asi = await _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id);
            if (asi == null) return NotFound();
            if (!ErisimYetkisiVarMi(asi.EvcilHayvan)) return Forbid();

            var hayvanId = asi.EvcilHayvanId;
            _db.AsiKayitlari.Remove(asi);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index), new { hayvanId });
        }
    }
}