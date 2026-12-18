using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models;
using PatiKlinik.Models.GorunumModelleri;
using PatiKlinik.Veri;

namespace PatiKlinik.Controllers
{
    public class HomeController : Controller
    {
        private readonly KlinikDbContext _db;

        public HomeController(KlinikDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var model = new AnaSayfaModeli
            {
                Klinik = await _db.KlinikBilgileri.FirstOrDefaultAsync(),
                Hizmetler = await _db.Hizmetler
                    .Where(h => h.AktifMi)
                    .OrderBy(h => h.Ucret)
                    .ToListAsync(),
                Veterinerler = await _db.Veterinerler
                    .Where(v => v.AktifMi)
                    .Include(v => v.VeterinerHizmetleri)
                        .ThenInclude(vh => vh.Hizmet)
                    .OrderBy(v => v.AdSoyad)
                    .ToListAsync(),
                ToplamHayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
                ToplamRandevuSayisi = await _db.Randevular.CountAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}