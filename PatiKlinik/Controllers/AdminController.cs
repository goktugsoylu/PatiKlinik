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

        // ==================== RANDEVU YÖNETİMİ ====================

        public async Task<IActionResult> Randevular(RandevuDurumu? durum = null)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            var liste = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            ViewBag.SeciliDurum = durum;
            return View(liste);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuOnayla(int id)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Sadece 'Bekliyor' durumundaki randevular onaylanabilir.";
                return RedirectToAction(nameof(Randevular));
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Randevular));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuReddet(int id)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Sadece 'Bekliyor' durumundaki randevular reddedilebilir.";
                return RedirectToAction(nameof(Randevular));
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Randevular));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuIptalEt(int id)
        {
            var randevu = await _db.Randevular.FindAsync(id);
            if (randevu == null) return NotFound();

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.IptalEdildi)
            {
                TempData["Hata"] = "Tamamlanmış veya zaten iptal edilmiş randevu iptal edilemez.";
                return RedirectToAction(nameof(Randevular));
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Randevular));
        }
    }
}