using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Dto
{
    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
    }

    public class MusaitlikDto
    {
        public string Gun { get; set; } = string.Empty;
        public string Baslangic { get; set; } = string.Empty;
        public string Bitis { get; set; } = string.Empty;
    }

    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public List<HizmetDto> Hizmetler { get; set; } = new();
        public List<MusaitlikDto> Musaitlikler { get; set; } = new();
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public string Tarih { get; set; } = string.Empty;
        public string EvcilHayvan { get; set; } = string.Empty;
        public string Veteriner { get; set; } = string.Empty;
        public string Hizmet { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string? MuayeneNotu { get; set; }
    }

    public class AsiDto
    {
        public int Id { get; set; }
        public string EvcilHayvan { get; set; } = string.Empty;
        public string AsiAdi { get; set; } = string.Empty;
        public string YapildigiTarih { get; set; } = string.Empty;
        public string SonrakiDozTarihi { get; set; } = string.Empty;
        public bool GecikmisMi { get; set; }
    }

    public class RandevuOlusturIstekDto
    {
        [Required]
        public int EvcilHayvanId { get; set; }

        [Required]
        public int VeterinerId { get; set; }

        [Required]
        public int HizmetId { get; set; }

        [Required]
        public DateTime RandevuTarihi { get; set; }
    }
}