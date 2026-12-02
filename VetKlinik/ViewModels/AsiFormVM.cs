using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class AsiFormVM : IValidatableObject
    {
        // aşının hangi hayvana ait olduğu (düzenlemede değiştirilemez)
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [Display(Name = "Aşı Adı")]
        public string? AsiAdi { get; set; }

        [Required(ErrorMessage = "{0} zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime? YapildigiTarih { get; set; }

        // tek dozluk aşılarda boş kalabilir
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz")]
        public DateTime? SonrakiDozTarihi { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (YapildigiTarih > DateTime.Today)
                yield return new ValidationResult("Yapıldığı tarih ileri bir tarih olamaz.", [nameof(YapildigiTarih)]);

            if (SonrakiDozTarihi <= YapildigiTarih)
                yield return new ValidationResult("Sonraki doz, yapıldığı tarihten sonra olmalıdır.", [nameof(SonrakiDozTarihi)]);
        }
    }
}
