using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class VeterinerMusaitlik
    {
        public int Id { get; set; }

        public int VeterinerId { get; set; }
        public Veteriner Veteriner { get; set; } = null!;

        [Required]
        public DayOfWeek Gun { get; set; }

        [Required]
        public TimeOnly BaslangicSaati { get; set; }

        [Required]
        public TimeOnly BitisSaati { get; set; }
    }
}