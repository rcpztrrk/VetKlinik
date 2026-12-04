namespace VetKlinik.Dtos
{
    // Hizmet türüne göre randevu sayısı ve ciro
    public class HizmetRaporuDto
    {
        public string Hizmet { get; set; } = "";
        public int RandevuSayisi { get; set; }
        public decimal Ciro { get; set; }
    }
}
