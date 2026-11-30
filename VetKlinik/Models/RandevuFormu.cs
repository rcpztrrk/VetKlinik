using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    // Randevu alma formunun alanları (veritabanı tablosu değil)
    public class RandevuFormu
    {
        [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçin")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçin")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Hekim seçin")]
        [Display(Name = "Hekim")]
        public int VeterinerId { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Saat seçin")]
        [Display(Name = "Saat")]
        public string? Saat { get; set; }
    }
}
