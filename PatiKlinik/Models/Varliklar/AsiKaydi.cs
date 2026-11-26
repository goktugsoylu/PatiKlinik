using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        [Required, StringLength(120)]
        public string AsiAdi { get; set; } = string.Empty;

        public DateOnly YapildigiTarih { get; set; }

        public DateOnly? SonrakiDozTarihi { get; set; }

        [StringLength(300)]
        public string? Notlar { get; set; }
    }
}