using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        // 3. günde Identity eklenince hayvan sahibinin User Id'si buraya bağlanacak
        [Required]
        public string SahipId { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Ad { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string Tur { get; set; } = string.Empty; // Örn: Kedi, Köpek, Kuş

        [StringLength(80)]
        public string? Irk { get; set; }

        public DateOnly DogumTarihi { get; set; }

        [Range(0.1, 200)]
        public decimal Kilo { get; set; }

        [StringLength(260)]
        public string? FotografYolu { get; set; }

        public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
        public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
    }
}