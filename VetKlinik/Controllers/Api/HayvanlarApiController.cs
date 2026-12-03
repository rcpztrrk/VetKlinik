using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Authorize]
    [Route("api/hayvanlar")]
    public class HayvanlarApiController : ControllerBase
    {
        private readonly IHayvanServisi _hayvanServisi;

        public HayvanlarApiController(IHayvanServisi hayvanServisi)
        {
            _hayvanServisi = hayvanServisi;
        }

        // GET /api/hayvanlar/1/asilar
        [HttpGet("{id}/asilar")]
        public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
        {
            var hayvan = await _hayvanServisi.GorebilecegiHayvanlar(User).FirstOrDefaultAsync(e => e.Id == id);
            if (hayvan == null)
                return NotFound(new { hata = "Evcil hayvan bulunamadı." });

            return Ok(AsiTakvimiDto.Olustur(hayvan));
        }
    }
}
