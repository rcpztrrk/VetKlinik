using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/hizmetler")]
    public class HizmetlerApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public HizmetlerApiController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET /api/hizmetler?maxUcret=1000&maxSure=60
        [HttpGet]
        public async Task<ActionResult<List<HizmetDto>>> Listele(decimal? maxUcret, int? maxSure)
        {
            var sorgu = _db.Hizmetler.AsQueryable();

            if (maxUcret != null)
                sorgu = sorgu.Where(h => h.Ucret <= maxUcret);
            if (maxSure != null)
                sorgu = sorgu.Where(h => h.SureDakika <= maxSure);

            var hizmetler = await sorgu
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                .ToListAsync();

            return Ok(hizmetler);
        }

        // GET /api/hizmetler/1
        [HttpGet("{id}")]
        public async Task<ActionResult<HizmetDto>> Getir(int id)
        {
            var h = await _db.Hizmetler.FindAsync(id);
            if (h == null)
                return NotFound(new { hata = "Hizmet bulunamadı." });

            return Ok(new HizmetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret });
        }
    }
}
