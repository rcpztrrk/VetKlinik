using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    // Hekim düzenleme formu
    public class VeterinerFormVM : IValidatableObject
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string? AdSoyad { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string? Uzmanlik { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Mesai Başlangıç")]
        public TimeOnly? BaslangicSaati { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Mesai Bitiş")]
        public TimeOnly? BitisSaati { get; set; }

        // işaretlenen hizmetlerin id'leri
        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> HizmetIdleri { get; set; } = new();

        // iki alana birlikte bakan kural
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BaslangicSaati >= BitisSaati)
                yield return new ValidationResult("Mesai bitişi başlangıçtan sonra olmalıdır.", [nameof(BitisSaati)]);
        }
    }

    // Yeni hekim formunda ek olarak giriş hesabı bilgileri var
    public class VeterinerEkleVM : VeterinerFormVM
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta yazın.")]
        [Display(Name = "E-posta")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string? Sifre { get; set; }
    }
}
