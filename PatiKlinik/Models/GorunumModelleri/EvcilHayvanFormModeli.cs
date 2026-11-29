using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.GorunumModelleri
{
    public class EvcilHayvanFormModeli
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur."), StringLength(80)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur."), StringLength(50)]
        [Display(Name = "Tür (Kedi, Köpek, Kuş vb.)")]
        public string Tur { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-1));

        [Required(ErrorMessage = "Kilo zorunludur."), Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; }

        [Display(Name = "Fotoğraf (İsteğe Bağlı)")]
        public IFormFile? Fotograf { get; set; }

        public string? MevcutFotografYolu { get; set; }
    }
}