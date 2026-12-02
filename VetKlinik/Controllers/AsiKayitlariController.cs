using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // Aşı kaydını Admin ve Veteriner girer, üye sadece kendi hayvanınınkileri görür.
    // Not: sınıftaki ve metottaki [Authorize] birlikte geçerli olur, ikisine de uymak gerekir.
    [Authorize(Roles = Personel + "," + VeriTohumlayici.UyeRol)]
    public class AsiKayitlariController : Controller
    {
        private const string Personel = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.VeterinerRol;

        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public AsiKayitlariController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // bir hayvanın aşı listesi; üye de açabilir ama sadece kendi hayvanınınkini
        public async Task<IActionResult> Index(int hayvanId)
        {
            var hayvan = await _db.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == hayvanId);

            if (hayvan == null)
                return NotFound();

            bool personelMi = User.IsInRole(VeriTohumlayici.AdminRol) || User.IsInRole(VeriTohumlayici.VeterinerRol);
            if (!personelMi && hayvan.SahipId != _userManager.GetUserId(User))
                return NotFound();

            return View(hayvan);
        }

        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Create(int hayvanId)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(hayvanId);
            if (hayvan == null)
                return NotFound();

            ViewBag.HayvanAdi = hayvan.Ad;
            return View(new AsiFormVM { EvcilHayvanId = hayvanId, YapildigiTarih = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Create(AsiFormVM form)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(form.EvcilHayvanId);
            if (hayvan == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = hayvan.Ad;
                return View(form);
            }

            var kayit = new AsiKaydi
            {
                AsiAdi = form.AsiAdi!,
                YapildigiTarih = form.YapildigiTarih!.Value,
                SonrakiDozTarihi = form.SonrakiDozTarihi,
                EvcilHayvanId = form.EvcilHayvanId
            };

            _db.AsiKayitlari.Add(kayit);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı eklendi.";
            return RedirectToAction(nameof(Index), new { hayvanId = kayit.EvcilHayvanId });
        }

        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Edit(int id)
        {
            var kayit = await _db.AsiKayitlari.FindAsync(id);
            if (kayit == null)
                return NotFound();

            return View(new AsiFormVM
            {
                EvcilHayvanId = kayit.EvcilHayvanId,
                AsiAdi = kayit.AsiAdi,
                YapildigiTarih = kayit.YapildigiTarih,
                SonrakiDozTarihi = kayit.SonrakiDozTarihi
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Edit(int id, AsiFormVM form)
        {
            var kayit = await _db.AsiKayitlari.FindAsync(id);
            if (kayit == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                form.EvcilHayvanId = kayit.EvcilHayvanId;
                return View(form);
            }

            // kayıt başka bir hayvana taşınmasın diye EvcilHayvanId'ye dokunmuyorum
            kayit.AsiAdi = form.AsiAdi!;
            kayit.YapildigiTarih = form.YapildigiTarih!.Value;
            kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı güncellendi.";
            return RedirectToAction(nameof(Index), new { hayvanId = kayit.EvcilHayvanId });
        }

        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Delete(int id)
        {
            var kayit = await _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null)
                return NotFound();

            return View(kayit);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var kayit = await _db.AsiKayitlari.FindAsync(id);
            if (kayit == null)
                return NotFound();

            _db.AsiKayitlari.Remove(kayit);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Aşı kaydı silindi.";
            return RedirectToAction(nameof(Index), new { hayvanId = kayit.EvcilHayvanId });
        }
    }
}
