using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class Randevu
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        public int VeterinerId { get; set; }
        public Veteriner Veteriner { get; set; } = null!;

        public int HizmetId { get; set; }
        public Hizmet Hizmet { get; set; } = null!;

        public DateTime RandevuTarihi { get; set; }

        // Randevu anındaki süre ve ücret kopyalanır (tarife değişse de eski kayıt bozulmaz)
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        public string? MuayeneNotu { get; set; }

        public DateTime OlusturulmaTarihi { get; set; } = DateTime.Now;
    }
}