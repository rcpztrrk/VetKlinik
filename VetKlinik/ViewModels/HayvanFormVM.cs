using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    // Evcil hayvan formu. SahipId bilerek yok, sahip sunucuda belirleniyor.
    public class HayvanFormVM : IValidatableObject
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Adı")]
        public string? Ad { get; set; }

        [Required(ErrorMessage = "Tür seçin.")]
        [Display(Name = "Tür")]
        public string? Tur { get; set; }

        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Range(0.01, 200, ErrorMessage = "Kilo 0 ile 200 arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public double? Kilo { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DogumTarihi > DateTime.Today)
                yield return new ValidationResult("Doğum tarihi ileri bir tarih olamaz.", [nameof(DogumTarihi)]);
        }
    }
}
