using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.GorunumModelleri
{
    public class RandevuOlusturmaModeli
    {
        [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
        [Display(Name = "Randevu Tarih ve Saati")]
        public DateTime RandevuTarihi { get; set; } = DateTime.Today.AddDays(1).AddHours(10);
    }
}