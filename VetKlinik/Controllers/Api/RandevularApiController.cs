using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers.Api
{
    // Randevu bilgileri kişisel olduğu için giriş yapmak gerekiyor
    [ApiController]
    [Authorize]
    [Route("api/randevular")]
    public class RandevularApiController : ControllerBase
    {
        private readonly IRandevuServisi _randevuServisi;
        private readonly UserManager<IdentityUser> _userManager;

        public RandevularApiController(IRandevuServisi randevuServisi, UserManager<IdentityUser> userManager)
        {
            _randevuServisi = randevuServisi;
            _userManager = userManager;
        }

        // GET /api/randevular?durum=Bekliyor&baslangic=2026-12-01&bitis=2026-12-31
        [HttpGet]
        public async Task<ActionResult<List<RandevuDto>>> Listele(RandevuDurumu? durum, DateOnly? baslangic, DateOnly? bitis)
        {
            if (baslangic != null && bitis != null && baslangic > bitis)
                return BadRequest(new { hata = "Başlangıç tarihi bitiş tarihinden sonra olamaz." });

            var sorgu = _randevuServisi.GorebilecegiRandevular(User);

            if (durum != null)
                sorgu = sorgu.Where(r => r.Durum == durum);
            if (baslangic != null)
            {
                var ilk = baslangic.Value.ToDateTime(TimeOnly.MinValue);
                sorgu = sorgu.Where(r => r.Tarih >= ilk);
            }
            if (bitis != null)
            {
                // bitiş günü de dahil olsun diye bir sonraki günün başına kadar alıyorum
                var son = bitis.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
                sorgu = sorgu.Where(r => r.Tarih < son);
            }

            var randevular = await sorgu.OrderBy(r => r.Tarih).ToListAsync();
            return Ok(randevular.Select(RandevuDto.Olustur).ToList());
        }

        // GET /api/randevular/1
        [HttpGet("{id}")]
        public async Task<ActionResult<RandevuDto>> Getir(int id)
        {
            var randevu = await _randevuServisi.GorebilecegiRandevular(User).FirstOrDefaultAsync(r => r.Id == id);
            if (randevu == null)
                return NotFound(new { hata = "Randevu bulunamadı." });

            return Ok(RandevuDto.Olustur(randevu));
        }

        // POST /api/randevular
        [HttpPost]
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<ActionResult<RandevuDto>> Olustur(RandevuOlusturDto dto)
        {
            var sonuc = await _randevuServisi.RandevuOlustur(
                _userManager.GetUserId(User)!, dto.EvcilHayvanId, dto.HizmetId, dto.VeterinerId, dto.Tarih!.Value);

            if (sonuc.Randevu == null)
                return BadRequest(new { hata = sonuc.Hata });

            // hayvan, hizmet ve hekim adları da gelsin diye tekrar okuyorum
            var randevu = await _randevuServisi.GorebilecegiRandevular(User).FirstAsync(r => r.Id == sonuc.Randevu.Id);

            // 201 Created + yeni kaydın adresi
            return CreatedAtAction(nameof(Getir), new { id = randevu.Id }, RandevuDto.Olustur(randevu));
        }
    }
}
