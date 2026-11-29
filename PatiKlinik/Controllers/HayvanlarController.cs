using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.GorunumModelleri;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    [Authorize]
    public class HayvanlarController : Controller
    {
        private readonly KlinikDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly IWebHostEnvironment _ortam;

        public HayvanlarController(KlinikDbContext db, UserManager<Kullanici> kullaniciYoneticisi, IWebHostEnvironment ortam)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _ortam = ortam;
        }

        private string MevcutKullaniciId() => _kullaniciYoneticisi.GetUserId(User)!;

        private bool ErisimYetkisiVarMi(EvcilHayvan hayvan) =>
            hayvan.SahipId == MevcutKullaniciId() || User.IsInRole("Admin");

        public async Task<IActionResult> Index()
        {
            var kullaniciId = MevcutKullaniciId();
            var sorgu = _db.EvcilHayvanlar.Include(h => h.AsiKayitlari).AsQueryable();

            if (!User.IsInRole("Admin"))
                sorgu = sorgu.Where(h => h.SahipId == kullaniciId);

            var liste = await sorgu.OrderBy(h => h.Ad).ToListAsync();
            return View(liste);
        }

        [HttpGet]
        public IActionResult Ekle() => View(new EvcilHayvanFormModeli());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(EvcilHayvanFormModeli model)
        {
            if (!ModelState.IsValid) return View(model);

            string? fotografYolu = await FotografKaydetAsync(model.Fotograf);
            if (model.Fotograf != null && fotografYolu == null)
            {
                ModelState.AddModelError(nameof(model.Fotograf), "Sadece .jpg, .jpeg, .png veya .webp (en fazla 2 MB) yüklenebilir.");
                return View(model);
            }

            var hayvan = new EvcilHayvan
            {
                SahipId = MevcutKullaniciId(),
                Ad = model.Ad,
                Tur = model.Tur,
                Irk = model.Irk,
                DogumTarihi = model.DogumTarihi,
                Kilo = model.Kilo,
                FotografYolu = fotografYolu
            };

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan kaydı oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null) return NotFound();
            if (!ErisimYetkisiVarMi(hayvan)) return Forbid(); // IDOR koruması

            var model = new EvcilHayvanFormModeli
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotografYolu = hayvan.FotografYolu
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(EvcilHayvanFormModeli model)
        {
            if (!ModelState.IsValid) return View(model);

            var hayvan = await _db.EvcilHayvanlar.FindAsync(model.Id);
            if (hayvan == null) return NotFound();
            if (!ErisimYetkisiVarMi(hayvan)) return Forbid(); // IDOR koruması

            if (model.Fotograf != null)
            {
                var yeniYol = await FotografKaydetAsync(model.Fotograf);
                if (yeniYol == null)
                {
                    ModelState.AddModelError(nameof(model.Fotograf), "Sadece .jpg, .jpeg, .png veya .webp (en fazla 2 MB) yüklenebilir.");
                    model.MevcutFotografYolu = hayvan.FotografYolu;
                    return View(model);
                }
                hayvan.FotografYolu = yeniYol;
            }

            hayvan.Ad = model.Ad;
            hayvan.Tur = model.Tur;
            hayvan.Irk = model.Irk;
            hayvan.DogumTarihi = model.DogumTarihi;
            hayvan.Kilo = model.Kilo;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await _db.EvcilHayvanlar.Include(h => h.Randevular).FirstOrDefaultAsync(h => h.Id == id);
            if (hayvan == null) return NotFound();
            if (!ErisimYetkisiVarMi(hayvan)) return Forbid(); // IDOR koruması

            if (hayvan.Randevular.Any())
            {
                TempData["Hata"] = "Randevu geçmişi bulunan evcil hayvan silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string?> FotografKaydetAsync(IFormFile? dosya)
        {
            if (dosya == null || dosya.Length == 0) return null;
            if (dosya.Length > 2 * 1024 * 1024) return null;

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            string[] izinli = { ".jpg", ".jpeg", ".png", ".webp" };
            if (!izinli.Contains(uzanti)) return null;

            var klasor = Path.Combine(_ortam.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using (var akis = new FileStream(tamYol, FileMode.Create))
                await dosya.CopyToAsync(akis);

            return $"/uploads/hayvanlar/{dosyaAdi}";
        }
    }
}