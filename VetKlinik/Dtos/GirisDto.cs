using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos
{
    public class GirisDto
    {
        [Required(ErrorMessage = "email zorunludur")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "sifre zorunludur")]
        public string? Sifre { get; set; }
    }
}
