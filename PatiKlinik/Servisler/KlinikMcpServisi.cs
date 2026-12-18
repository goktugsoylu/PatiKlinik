using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Servisler
{
    public class KlinikMcpServisi
    {
        private readonly KlinikDbContext _db;
        private readonly IRandevuServisi _randevuServisi;

        public KlinikMcpServisi(KlinikDbContext db, IRandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        public object AraclariListele()
        {
            return new object[]
            {
                new
                {
                    name = "hizmetleri_listele",
                    description = "Klinikte sunulan aktif hizmetleri, sürelerini ve ücretlerini listeler.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                },
                new
                {
                    name = "uygun_saatler",
                    description = "Belirtilen hizmet ve tarih için müsait olan veteriner hekimleri ve boş saat aralıklarını listeler.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            hizmetId = new { type = "integer", description = "Hizmet ID'si" },
                            tarih = new { type = "string", description = "Tarih (YYYY-MM-DD formatında, örn: 2026-12-21)" }
                        },
                        required = new[] { "hizmetId", "tarih" }
                    }
                },
                new
                {
                    name = "asi_takvimi",
                    description = "Oturumdaki kullanıcının belirtilen evcil hayvanına ait geçmiş ve yaklaşan aşı kayıtlarını döndürür.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            hayvanAdi = new { type = "string", description = "Evcil hayvanın adı (örn: Pamuk)" }
                        },
                        required = new[] { "hayvanAdi" }
                    }
                },
                new
                {
                    name = "randevu_olustur",
                    description = "Oturumdaki kullanıcının evcil hayvanı için 'Bekliyor' durumunda yeni randevu oluşturur; çakışma veya müsaitlik sorunu varsa nedenini açıklar.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            evcilHayvanId = new { type = "integer", description = "Evcil hayvan ID'si" },
                            veterinerId = new { type = "integer", description = "Veteriner hekim ID'si" },
                            hizmetId = new { type = "integer", description = "Hizmet ID'si" },
                            randevuTarihi = new { type = "string", description = "Randevu tarih ve saati (YYYY-MM-DDTHH:mm, örn: 2026-12-21T10:00)" }
                        },
                        required = new[] { "evcilHayvanId", "veterinerId", "hizmetId", "randevuTarihi" }
                    }
                }
            };
        }

        public async Task<string> AracCalistirAsync(
            string aracAdi,
            JsonElement? argumanlar,
            string kullaniciId,
            bool adminMi)
        {
            switch (aracAdi)
            {
                case "hizmetleri_listele":
                    {
                        var liste = await _db.Hizmetler
                            .Where(h => h.AktifMi)
                            .OrderBy(h => h.Ucret)
                            .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
                            .ToListAsync();

                        return JsonSerializer.Serialize(liste);
                    }

                case "uygun_saatler":
                    {
                        if (!argumanlar.HasValue ||
                            !argumanlar.Value.TryGetProperty("hizmetId", out var hIdEl) || !hIdEl.TryGetInt32(out var hizmetId) ||
                            !argumanlar.Value.TryGetProperty("tarih", out var tarihEl) || !DateOnly.TryParse(tarihEl.GetString(), out var tarih))
                        {
                            return "Geçerli bir hizmetId ve tarih (YYYY-MM-DD) belirtilmelidir.";
                        }

                        var hizmet = await _db.Hizmetler.FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi);
                        if (hizmet == null)
                            return "Seçilen hizmet bulunamadı veya aktif değil.";

                        var gun = tarih.DayOfWeek;
                        var veterinerler = await _db.Veterinerler
                            .Where(v => v.AktifMi && v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId))
                            .Include(v => v.Musaitlikler)
                            .ToListAsync();

                        var gununRandevulari = await _db.Randevular
                            .Where(r => r.RandevuTarihi.Date == tarih.ToDateTime(TimeOnly.MinValue).Date
                                        && r.Durum != RandevuDurumu.Reddedildi
                                        && r.Durum != RandevuDurumu.IptalEdildi)
                            .ToListAsync();

                        var sonuclar = new List<object>();

                        foreach (var vet in veterinerler)
                        {
                            var gunMusaitlikleri = vet.Musaitlikler.Where(m => m.Gun == gun).ToList();
                            var bosSaatler = new List<string>();

                            foreach (var m in gunMusaitlikleri)
                            {
                                var baslangic = tarih.ToDateTime(m.BaslangicSaati);
                                var bitisSiniri = tarih.ToDateTime(m.BitisSaati);

                                while (baslangic.AddMinutes(hizmet.SureDakika) <= bitisSiniri)
                                {
                                    var bitis = baslangic.AddMinutes(hizmet.SureDakika);
                                    var cakisiyor = gununRandevulari.Any(r =>
                                        r.VeterinerId == vet.Id &&
                                        baslangic < r.RandevuTarihi.AddMinutes(r.SureDakika) &&
                                        bitis > r.RandevuTarihi);

                                    if (!cakisiyor && baslangic > DateTime.Now)
                                        bosSaatler.Add(baslangic.ToString("HH:mm"));

                                    baslangic = baslangic.AddMinutes(hizmet.SureDakika);
                                }
                            }

                            if (bosSaatler.Any())
                            {
                                sonuclar.Add(new
                                {
                                    VeterinerId = vet.Id,
                                    vet.AdSoyad,
                                    vet.UzmanlikAlani,
                                    BosSaatler = bosSaatler
                                });
                            }
                        }

                        if (!sonuclar.Any())
                            return $"{tarih:yyyy-MM-dd} tarihinde '{hizmet.Ad}' hizmeti için uygun saat bulunamadı.";

                        return JsonSerializer.Serialize(sonuclar);
                    }

                case "asi_takvimi":
                    {
                        var hayvanAdi = argumanlar.HasValue && argumanlar.Value.TryGetProperty("hayvanAdi", out var adEl)
                            ? adEl.GetString()
                            : null;

                        if (string.IsNullOrWhiteSpace(hayvanAdi))
                            return "Lütfen evcil hayvan adını belirtin.";

                        var bugun = DateOnly.FromDateTime(DateTime.Today);
                        var sorgu = _db.AsiKayitlari
                            .Include(a => a.EvcilHayvan)
                            .Where(a => a.EvcilHayvan.Ad.Contains(hayvanAdi))
                            .AsQueryable();

                        // Kullanıcı izolasyonu (IDOR koruması)
                        if (!adminMi)
                            sorgu = sorgu.Where(a => a.EvcilHayvan.SahipId == kullaniciId);

                        var asilar = await sorgu
                            .OrderBy(a => a.SonrakiDozTarihi)
                            .Select(a => new
                            {
                                EvcilHayvanId = a.EvcilHayvanId,
                                EvcilHayvan = a.EvcilHayvan.Ad,
                                a.AsiAdi,
                                YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                                SonrakiDozTarihi = a.SonrakiDozTarihi.HasValue ? a.SonrakiDozTarihi.Value.ToString("yyyy-MM-dd") : "Tek Doz",
                                Durum = !a.SonrakiDozTarihi.HasValue
                                    ? "Tek Doz"
                                    : a.SonrakiDozTarihi.Value < bugun
                                        ? "Gecikmiş"
                                        : "Yaklaşıyor / Planlı"
                            })
                            .ToListAsync();

                        if (!asilar.Any())
                            return $"Size ait '{hayvanAdi}' isimli evcil hayvanın aşı kaydı bulunamadı.";

                        return JsonSerializer.Serialize(asilar);
                    }

                case "randevu_olustur":
                    {
                        if (!argumanlar.HasValue ||
                            !argumanlar.Value.TryGetProperty("evcilHayvanId", out var hIdEl) || !hIdEl.TryGetInt32(out var evcilHayvanId) ||
                            !argumanlar.Value.TryGetProperty("veterinerId", out var vIdEl) || !vIdEl.TryGetInt32(out var veterinerId) ||
                            !argumanlar.Value.TryGetProperty("hizmetId", out var hizEl) || !hizEl.TryGetInt32(out var hizmetId) ||
                            !argumanlar.Value.TryGetProperty("randevuTarihi", out var tEl) || !DateTime.TryParse(tEl.GetString(), out var randevuTarihi))
                        {
                            return "Eksik veya geçersiz parametre. evcilHayvanId, veterinerId, hizmetId ve randevuTarihi (YYYY-MM-DDTHH:mm) gereklidir.";
                        }

                        // MVC ile aynı iş kuralları servisi (IRandevuServisi) çağrılıyor
                        var sonuc = await _randevuServisi.RandevuOlusturAsync(
                            kullaniciId,
                            adminMi,
                            evcilHayvanId,
                            veterinerId,
                            hizmetId,
                            randevuTarihi);

                        if (!sonuc.Basarili)
                            return JsonSerializer.Serialize(new { Basarili = false, Hata = sonuc.Mesaj });

                        return JsonSerializer.Serialize(new
                        {
                            Basarili = true,
                            Mesaj = sonuc.Mesaj,
                            RandevuId = sonuc.Randevu!.Id,
                            Tarih = sonuc.Randevu.RandevuTarihi.ToString("yyyy-MM-dd HH:mm"),
                            Durum = sonuc.Randevu.Durum.ToString()
                        });
                    }

                default:
                    throw new InvalidOperationException($"Bilinmeyen MCP aracı: {aracAdi}");
            }
        }
    }
}