using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class KlinikFormVM : IValidatableObject
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Klinik Adı")]
        public string? Ad { get; set; }

        [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }

        [RegularExpression(@"^[0-9 ]{10,15}$", ErrorMessage = "Telefon sadece rakam ve boşluktan oluşmalı.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Açılış Saati")]
        public TimeOnly? AcilisSaati { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Kapanış Saati")]
        public TimeOnly? KapanisSaati { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (AcilisSaati >= KapanisSaati)
                yield return new ValidationResult("Kapanış saati açılıştan sonra olmalıdır.", [nameof(KapanisSaati)]);
        }
    }
}
