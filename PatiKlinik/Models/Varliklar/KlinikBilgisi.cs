using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class KlinikBilgisi
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(250)]
        public string Adres { get; set; } = string.Empty;

        [StringLength(20)]
        public string Telefon { get; set; } = string.Empty;

        public TimeOnly AcilisSaati { get; set; } = new TimeOnly(9, 0);
        public TimeOnly KapanisSaati { get; set; } = new TimeOnly(18, 0);
    }
}