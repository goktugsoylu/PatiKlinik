using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace PatiKlinik.Models.Varliklar
{
    public class Kullanici : IdentityUser
    {
        [Required, StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;
    }
}