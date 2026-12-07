using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PatiKlinik.Models.Varliklar;
using PatiKlinik.Veri;

namespace PatiKlinik.Servisler
{
    public class KlinikMcpServisi
    {
        private readonly KlinikDbContext _db;

        public KlinikMcpServisi(KlinikDbContext db)
        {
            _db = db;
        }

        public object AraclariListele()
        {
            return new object[]
            {
                new
                {
                    name = "klinik_bilgisi_getir",
                    description = "Kliniğin adını, adresini, telefonunu ve çalışma saatlerini döndürür.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                },
                new
                {
                    name = "hizmetleri_listele",
                    description = "Klinikte sunulan aktif hizmetleri, sürelerini ve ücretlerini listeler.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            maxUcret = new { type = "number", description = "İsteğe bağlı maksimum ücret filtresi (TL)" }
                        },
                        required = Array.Empty<string>()
                    }
                },
                new
                {
                    name = "musait_veterinerleri_bul",
                    description = "Belirtilen uzmanlık veya güne göre aktif veteriner hekimleri ve müsaitlik saatlerini döndürür.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new
                        {
                            uzmanlik = new { type = "string", description = "Uzmanlık alanı anahtar kelimesi (örn: Cerrahi)" },
                            gun = new { type = "string", description = "Haftanın günü (Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday)" }
                        },
                        required = Array.Empty<string>()
                    }
                },
                new
                {
                    name = "randevu_ozeti_getir",
                    description = "Klinikteki toplam randevu sayılarını durumlarına göre özetler.",
                    inputSchema = new
                    {
                        type = "object",
                        properties = new { },
                        required = Array.Empty<string>()
                    }
                }
            };
        }

        public async Task<string> AracCalistirAsync(string aracAdi, JsonElement? argumanlar)
        {
            switch (aracAdi)
            {
                case "klinik_bilgisi_getir":
                    {
                        var klinik = await _db.KlinikBilgileri.FirstOrDefaultAsync();
                        if (klinik == null) return "Klinik bilgisi bulunamadı.";

                        return JsonSerializer.Serialize(new
                        {
                            klinik.Ad,
                            klinik.Adres,
                            klinik.Telefon,
                            Acilis = klinik.AcilisSaati.ToString("HH:mm"),
                            Kapanis = klinik.KapanisSaati.ToString("HH:mm")
                        });
                    }

                case "hizmetleri_listele":
                    {
                        var sorgu = _db.Hizmetler.Where(h => h.AktifMi).AsQueryable();

                        if (argumanlar.HasValue && argumanlar.Value.TryGetProperty("maxUcret", out var maxUcretEl) && maxUcretEl.TryGetDecimal(out var maxUcret))
                            sorgu = sorgu.Where(h => h.Ucret <= maxUcret);

                        var liste = await sorgu
                            .OrderBy(h => h.Ucret)
                            .Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
                            .ToListAsync();

                        return JsonSerializer.Serialize(liste);
                    }

                case "musait_veterinerleri_bul":
                    {
                        var sorgu = _db.Veterinerler.Where(v => v.AktifMi).AsQueryable();

                        if (argumanlar.HasValue && argumanlar.Value.TryGetProperty("uzmanlik", out var uzmEl))
                        {
                            var uzm = uzmEl.GetString();
                            if (!string.IsNullOrWhiteSpace(uzm))
                                sorgu = sorgu.Where(v => v.UzmanlikAlani.Contains(uzm));
                        }

                        if (argumanlar.HasValue && argumanlar.Value.TryGetProperty("gun", out var gunEl))
                        {
                            var gunStr = gunEl.GetString();
                            if (Enum.TryParse<DayOfWeek>(gunStr, true, out var gun))
                                sorgu = sorgu.Where(v => v.Musaitlikler.Any(m => m.Gun == gun));
                        }

                        var liste = await sorgu
                            .OrderBy(v => v.AdSoyad)
                            .Select(v => new
                            {
                                v.Id,
                                v.AdSoyad,
                                v.UzmanlikAlani,
                                Musaitlikler = v.Musaitlikler.Select(m => new
                                {
                                    Gun = m.Gun.ToString(),
                                    Saat = $"{m.BaslangicSaati:HH:mm}-{m.BitisSaati:HH:mm}"
                                })
                            })
                            .ToListAsync();

                        return JsonSerializer.Serialize(liste);
                    }

                case "randevu_ozeti_getir":
                    {
                        var ozet = await _db.Randevular
                            .GroupBy(r => r.Durum)
                            .Select(g => new { Durum = g.Key.ToString(), Adet = g.Count() })
                            .ToListAsync();

                        return JsonSerializer.Serialize(new
                        {
                            ToplamRandevu = ozet.Sum(x => x.Adet),
                            DurumDagilimi = ozet
                        });
                    }

                default:
                    throw new InvalidOperationException($"Bilinmeyen MCP aracı: {aracAdi}");
            }
        }
    }
}