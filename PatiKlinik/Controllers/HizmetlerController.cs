using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetlerController : Controller
    {
        private readonly KlinikDbContext _db;

        public HizmetlerController(KlinikDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View(hizmetler);
        }

        [HttpGet]
        public IActionResult Ekle() => View(new Hizmet { SureDakika = 30, AktifMi = true });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Hizmet model)
        {
            if (!ModelState.IsValid) return View(model);

            _db.Hizmetler.Add(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Hizmet eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(Hizmet model)
        {
            if (!ModelState.IsValid) return View(model);

            _db.Hizmetler.Update(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Hizmet güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _db.Hizmetler.Include(h => h.Randevular).FirstOrDefaultAsync(h => h.Id == id);
            if (hizmet == null) return NotFound();

            if (hizmet.Randevular.Any())
            {
                TempData["Hata"] = "Bu hizmete bağlı randevu olduğu için silinemez. Pasif hale getirebilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}