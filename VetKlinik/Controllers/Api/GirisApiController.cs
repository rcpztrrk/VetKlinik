using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api
{
    // MCP istemcisinin tarayıcısı ve çerezi yok, bu yüzden buradan token alıp onunla bağlanıyor
    [ApiController]
    [Route("api/giris")]
    public class GirisApiController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly SignInManager<IdentityUser> _signInManager;

        public GirisApiController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // POST /api/giris
        [HttpPost]
        public async Task<IActionResult> Giris(GirisDto dto)
        {
            var kullanici = await _userManager.FindByEmailAsync(dto.Email!);
            if (kullanici == null)
                return Unauthorized(new { hata = "E-posta veya şifre hatalı." });

            var sonuc = await _signInManager.CheckPasswordSignInAsync(kullanici, dto.Sifre!, lockoutOnFailure: true);
            if (!sonuc.Succeeded)
                return Unauthorized(new { hata = "E-posta veya şifre hatalı." });

            // kullanıcının id'si ve rolleri token'ın içine yazılır
            var principal = await _signInManager.CreateUserPrincipalAsync(kullanici);
            return SignIn(principal, IdentityConstants.BearerScheme);
        }
    }
}
