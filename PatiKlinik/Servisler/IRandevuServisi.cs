using PatiKlinik.Models.Varliklar;

namespace PatiKlinik.Servisler
{
    public interface IRandevuServisi
    {
        Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            string kullaniciId,
            bool adminMi,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime randevuTarihi);

        Task<(bool Basarili, string Mesaj)> RandevuIptalEtAsync(
            int randevuId,
            string kullaniciId,
            bool adminMi);
    }
}