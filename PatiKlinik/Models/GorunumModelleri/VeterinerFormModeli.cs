using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.GorunumModelleri
{
    public class VeterinerFormModeli
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur."), StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur."), StringLength(150)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz."), StringLength(120)]
        [Display(Name = "E-posta (Giriş için)")]
        public string Eposta { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [DataType(DataType.Password), StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [Display(Name = "Giriş Şifresi (Yeni kayıtta zorunlu)")]
        public string? Sifre { get; set; }

        [Display(Name = "Aktif Mi?")]
        public bool AktifMi { get; set; } = true;

        public List<int> SeciliHizmetIdleri { get; set; } = new();
    }
}