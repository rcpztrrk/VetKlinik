using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/veterinerler")]
    public class VeterinerlerApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuServisi _randevuServisi;

        public VeterinerlerApiController(ApplicationDbContext db, IRandevuServisi randevuServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
        }

        // GET /api/veterinerler?hizmetId=1&uzmanlik=cerrahi
        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Listele(int? hizmetId, string? uzmanlik)
        {
            var sorgu = _db.Veterinerler.Include(v => v.Hizmetler).AsQueryable();

            if (hizmetId != null)
                sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
            if (!string.IsNullOrWhiteSpace(uzmanlik))
                sorgu = sorgu.Where(v => v.Uzmanlik.Contains(uzmanlik));

            var hekimler = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

            return Ok(hekimler.Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                Uzmanlik = v.Uzmanlik,
                BaslangicSaati = v.BaslangicSaati.ToString("HH:mm"),
                BitisSaati = v.BitisSaati.ToString("HH:mm"),
                Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
            }).ToList());
        }

        // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10
        [HttpGet("uygun")]
        public async Task<ActionResult<List<UygunHekimDto>>> Uygun(int hizmetId, DateOnly tarih)
        {
            return Ok(await _randevuServisi.UygunHekimleriGetir(hizmetId, tarih));
        }

        // GET /api/veterinerler/1/uygun-saatler?hizmetId=2&tarih=2026-12-10
        [HttpGet("{id}/uygun-saatler")]
        public async Task<ActionResult<List<string>>> UygunSaatler(int id, int hizmetId, DateOnly tarih)
        {
            if (!await _db.Veterinerler.AnyAsync(v => v.Id == id))
                return NotFound(new { hata = "Hekim bulunamadı." });
            if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
                return NotFound(new { hata = "Hizmet bulunamadı." });

            var saatler = await _randevuServisi.UygunSaatleriGetir(id, hizmetId, tarih);
            return Ok(saatler.Select(s => s.ToString("HH:mm")).ToList());
        }
    }
}
