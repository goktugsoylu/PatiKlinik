using PatiKlinik.Models.Varliklar;

namespace PatiKlinik.Models.GorunumModelleri
{
    public class AnaSayfaModeli
    {
        public KlinikBilgisi? Klinik { get; set; }
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<Veteriner> Veterinerler { get; set; } = new();
        public int ToplamHayvanSayisi { get; set; }
        public int ToplamRandevuSayisi { get; set; }
    }
}