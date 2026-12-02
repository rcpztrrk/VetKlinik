using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetKlinik.Models;

namespace VetKlinik.ViewModels
{
    public class MuayeneVM
    {
        [Required(ErrorMessage = "{0} zorunludur.")]
        [StringLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        // sadece sayfada göstermek için, formdan doldurulmaz
        [BindNever]
        [ValidateNever]
        public Randevu? Randevu { get; set; }
    }
}
