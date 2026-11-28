using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.GorunumModelleri;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerlerController : Controller
    {
        private readonly KlinikDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerlerController(KlinikDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        public async Task<IActionResult> Index()
        {
            var liste = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetleri).ThenInclude(vh => vh.Hizmet)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View(liste);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            ViewBag.TumHizmetler = await _db.Hizmetler.Where(h => h.AktifMi).OrderBy(h => h.Ad).ToListAsync();
            return View(new VeterinerFormModeli());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(VeterinerFormModeli model)
        {
            if (string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError(nameof(model.Sifre), "Yeni veteriner için giriş şifresi zorunludur.");

            if (!ModelState.IsValid)
            {
                ViewBag.TumHizmetler = await _db.Hizmetler.Where(h => h.AktifMi).OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            // Veteriner için Identity hesabı oluştur
            var kullanici = new Kullanici
            {
                UserName = model.Eposta,
                Email = model.Eposta,
                AdSoyad = model.AdSoyad,
                EmailConfirmed = true
            };

            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError("", hata.Description);

                ViewBag.TumHizmetler = await _db.Hizmetler.Where(h => h.AktifMi).OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Veteriner");

            var veteriner = new Veteriner
            {
                KullaniciId = kullanici.Id,
                AdSoyad = model.AdSoyad,
                UzmanlikAlani = model.UzmanlikAlani,
                Eposta = model.Eposta,
                Telefon = model.Telefon,
                AktifMi = model.AktifMi
            };

            foreach (var hizmetId in model.SeciliHizmetIdleri)
                veteriner.VeterinerHizmetleri.Add(new VeterinerHizmet { HizmetId = hizmetId });

            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = "Veteriner hekim ve giriş hesabı oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetleri)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            ViewBag.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

            var model = new VeterinerFormModeli
            {
                Id = vet.Id,
                AdSoyad = vet.AdSoyad,
                UzmanlikAlani = vet.UzmanlikAlani,
                Eposta = vet.Eposta ?? string.Empty,
                Telefon = vet.Telefon,
                AktifMi = vet.AktifMi,
                SeciliHizmetIdleri = vet.VeterinerHizmetleri.Select(vh => vh.HizmetId).ToList()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(VeterinerFormModeli model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            var vet = await _db.Veterinerler
                .Include(v => v.VeterinerHizmetleri)
                .FirstOrDefaultAsync(v => v.Id == model.Id);
            if (vet == null) return NotFound();

            vet.AdSoyad = model.AdSoyad;
            vet.UzmanlikAlani = model.UzmanlikAlani;
            vet.Eposta = model.Eposta;
            vet.Telefon = model.Telefon;
            vet.AktifMi = model.AktifMi;

            vet.VeterinerHizmetleri.Clear();
            foreach (var hizmetId in model.SeciliHizmetIdleri)
                vet.VeterinerHizmetleri.Add(new VeterinerHizmet { VeterinerId = vet.Id, HizmetId = hizmetId });

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Veteriner bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var vet = await _db.Veterinerler.Include(v => v.Randevular).FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            if (vet.Randevular.Any())
            {
                TempData["Hata"] = "Randevusu bulunan veteriner silinemez. Pasif yapabilirsiniz.";
                return RedirectToAction(nameof(Index));
            }

            _db.Veterinerler.Remove(vet);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Veteriner silindi.";
            return RedirectToAction(nameof(Index));
        }

        // --- MÜSAİTLİK SAATLERİ ---
        [HttpGet]
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var vet = await _db.Veterinerler
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            vet.Musaitlikler = vet.Musaitlikler.OrderBy(m => m.Gun).ThenBy(m => m.BaslangicSaati).ToList();
            return View(vet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeOnly baslangicSaati, TimeOnly bitisSaati)
        {
            if (bitisSaati <= baslangicSaati)
            {
                TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            var cakisiyorMu = await _db.VeterinerMusaitlikleri.AnyAsync(m =>
                m.VeterinerId == veterinerId && m.Gun == gun &&
                m.BaslangicSaati < bitisSaati && m.BitisSaati > baslangicSaati);

            if (cakisiyorMu)
            {
                TempData["Hata"] = "Bu gün için girilen saat aralığı mevcut bir müsaitlikle çakışıyor.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            _db.VeterinerMusaitlikleri.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati
            });
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Müsaitlik saati eklendi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
        {
            var kayit = await _db.VeterinerMusaitlikleri.FindAsync(id);
            if (kayit != null)
            {
                _db.VeterinerMusaitlikleri.Remove(kayit);
                await _db.SaveChangesAsync();
                TempData["Mesaj"] = "Müsaitlik kaydı silindi.";
            }
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }
    }
}