using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly KlinikDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerPanelController(KlinikDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private async Task<Veteriner?> MevcutVeterinerAsync()
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
            return await _db.Veterinerler.FirstOrDefaultAsync(v => v.KullaniciId == kullaniciId);
        }

        public async Task<IActionResult> Index(RandevuDurumu? durum = null)
        {
            var veteriner = await MevcutVeterinerAsync();
            if (veteriner == null)
                return NotFound("Bu kullanıcı hesabına bağlı bir veteriner kaydı bulunamadı.");

            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r => r.VeterinerId == veteriner.Id);

            if (durum.HasValue)
                sorgu = sorgu.Where(r => r.Durum == durum.Value);

            var randevular = await sorgu
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            ViewBag.VeterinerAdi = veteriner.AdSoyad;
            ViewBag.SeciliDurum = durum;

            return View(randevular);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id)
        {
            var veteriner = await MevcutVeterinerAsync();
            var randevu = await _db.Randevular.FindAsync(id);

            if (randevu == null || veteriner == null) return NotFound();
            if (randevu.VeterinerId != veteriner.Id) return Forbid(); // IDOR koruması

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Sadece bekleyen randevular onaylanabilir.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id)
        {
            var veteriner = await MevcutVeterinerAsync();
            var randevu = await _db.Randevular.FindAsync(id);

            if (randevu == null || veteriner == null) return NotFound();
            if (randevu.VeterinerId != veteriner.Id) return Forbid(); // IDOR koruması

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Sadece bekleyen randevular reddedilebilir.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Muayene(int id)
        {
            var veteriner = await MevcutVeterinerAsync();
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null || veteriner == null) return NotFound();
            if (randevu.VeterinerId != veteriner.Id) return Forbid(); // IDOR koruması

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Muayene(int id, string? muayeneNotu, bool tamamla)
        {
            var veteriner = await MevcutVeterinerAsync();
            var randevu = await _db.Randevular.FindAsync(id);

            if (randevu == null || veteriner == null) return NotFound();
            if (randevu.VeterinerId != veteriner.Id) return Forbid(); // IDOR koruması

            randevu.MuayeneNotu = muayeneNotu?.Trim();
            if (tamamla)
                randevu.Durum = RandevuDurumu.Tamamlandi;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = tamamla
                ? "Muayene notu kaydedildi ve randevu tamamlandı."
                : "Muayene notu güncellendi.";

            return RedirectToAction(nameof(Index));
        }
    }
}