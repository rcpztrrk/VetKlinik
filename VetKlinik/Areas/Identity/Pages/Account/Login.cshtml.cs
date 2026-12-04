using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetKlinik.Areas.Identity.Pages.Account
{
    // Hazır Identity giriş sayfasının yerine Türkçe giriş sayfası
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _girisYoneticisi;

        public LoginModel(SignInManager<IdentityUser> girisYoneticisi)
        {
            _girisYoneticisi = girisYoneticisi;
        }

        [BindProperty]
        public GirisBilgisi Girdi { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class GirisBilgisi
        {
            [Required(ErrorMessage = "E-posta zorunludur")]
            [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin")]
            [Display(Name = "E-posta")]
            public string Email { get; set; } = "";

            [Required(ErrorMessage = "Şifre zorunludur")]
            [DataType(DataType.Password)]
            [Display(Name = "Şifre")]
            public string Sifre { get; set; } = "";

            [Display(Name = "Beni hatırla")]
            public bool BeniHatirla { get; set; }
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return Page();

            // kullanıcı adı olarak e-posta kullanılıyor
            var sonuc = await _girisYoneticisi.PasswordSignInAsync(Girdi.Email, Girdi.Sifre, Girdi.BeniHatirla, lockoutOnFailure: false);
            if (sonuc.Succeeded)
                return LocalRedirect(returnUrl);

            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return Page();
        }
    }
}
