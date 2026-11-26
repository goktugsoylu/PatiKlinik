using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Aciklama { get; set; }

        [Range(10, 480)]
        public int SureDakika { get; set; }

        [Range(0, 100000)]
        public decimal Ucret { get; set; }

        public bool AktifMi { get; set; } = true;

        public ICollection<VeterinerHizmet> VeterinerHizmetleri { get; set; } = new List<VeterinerHizmet>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}