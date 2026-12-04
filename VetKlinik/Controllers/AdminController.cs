using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers
{
    // Admin paneli: özet sayılar, bekleyen randevular, hizmet raporu
    [Authorize(Roles = VeriTohumlayici.AdminRol)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IRandevuServisi _randevuServisi;

        public AdminController(ApplicationDbContext db, UserManager<IdentityUser> userManager, IRandevuServisi randevuServisi)
        {
            _db = db;
            _userManager = userManager;
            _randevuServisi = randevuServisi;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Klinik = await _db.Klinikler.FirstAsync();
            ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
            ViewBag.HekimSayisi = await _db.Veterinerler.CountAsync();
            ViewBag.UyeSayisi = (await _userManager.GetUsersInRoleAsync(VeriTohumlayici.UyeRol)).Count;
            ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();

            ViewBag.Bekleyenler = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.Tarih)
                .ToListAsync();

            var rapor = await _randevuServisi.HizmetRaporu();
            return View(rapor);
        }
    }
}
