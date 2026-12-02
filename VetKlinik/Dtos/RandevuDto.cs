using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.Dtos
{
    // API'nin döndürdüğü randevu bilgisi
    public class RandevuDto
    {
        public int Id { get; set; }
        public DateTime Tarih { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = "";
        public string? MuayeneNotu { get; set; }
        public string? Hayvan { get; set; }
        public string? Hizmet { get; set; }
        public string? Hekim { get; set; }

        // Randevu nesnesini DTO'ya çevirir
        public static RandevuDto Olustur(Randevu r)
        {
            return new RandevuDto
            {
                Id = r.Id,
                Tarih = r.Tarih,
                SureDakika = r.SureDakika,
                Ucret = r.Ucret,
                Durum = r.Durum.ToString(),
                MuayeneNotu = r.MuayeneNotu,
                Hayvan = r.EvcilHayvan?.Ad,
                Hizmet = r.Hizmet?.Ad,
                Hekim = r.Veteriner?.AdSoyad
            };
        }
    }

    // Randevu oluştururken API'ye gönderilen bilgiler
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "evcilHayvanId zorunludur")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "hizmetId zorunludur")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "veterinerId zorunludur")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "tarih zorunludur")]
        public DateTime? Tarih { get; set; }
    }
}
