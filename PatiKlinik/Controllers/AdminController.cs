using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly KlinikDbContext _db;

        public AdminController(KlinikDbContext db) => _db = db;

        public async Task<IActionResult> Index()
        {
            ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
            ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
            ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync();
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> KlinikDuzenle()
        {
            var klinik = await _db.KlinikBilgileri.FirstOrDefaultAsync();
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikDuzenle(KlinikBilgisi model)
        {
            if (model.KapanisSaati <= model.AcilisSaati)
                ModelState.AddModelError("", "Kapanış saati açılış saatinden sonra olmalıdır.");

            if (!ModelState.IsValid) return View(model);

            _db.KlinikBilgileri.Update(model);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(KlinikDuzenle));
        }
    }
}