using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class Veteriner
    {
        public int Id { get; set; }

        // 3. günde Identity eklenince ilgili veteriner kullanıcı hesabına bağlanacak
        public string? KullaniciId { get; set; }

        [Required, StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [EmailAddress, StringLength(120)]
        public string? Eposta { get; set; }

        [StringLength(20)]
        public string? Telefon { get; set; }

        public bool AktifMi { get; set; } = true;

        public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new List<VeterinerHizmet>();
        public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}