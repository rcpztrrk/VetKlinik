using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Authorize(Roles = VeriTohumlayici.AdminRol)]
    [Route("api/raporlar")]
    public class RaporlarApiController : ControllerBase
    {
        private readonly IRandevuServisi _randevuServisi;

        public RaporlarApiController(IRandevuServisi randevuServisi)
        {
            _randevuServisi = randevuServisi;
        }

        // GET /api/raporlar/hizmetler
        [HttpGet("hizmetler")]
        public async Task<ActionResult<List<HizmetRaporuDto>>> Hizmetler()
        {
            return Ok(await _randevuServisi.HizmetRaporu());
        }
    }
}
