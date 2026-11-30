using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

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
            return View(new AsiKaydi { EvcilHayvanId = hayvanId, YapildigiTarih = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Create([Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi,EvcilHayvanId")] AsiKaydi kayit)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(kayit.EvcilHayvanId);
            if (hayvan == null)
                return NotFound();

            TarihleriKontrolEt(kayit);

            if (!ModelState.IsValid)
            {
                ViewBag.HayvanAdi = hayvan.Ad;
                return View(kayit);
            }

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

            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
        {
            if (id != form.Id)
                return BadRequest();

            var kayit = await _db.AsiKayitlari.FindAsync(id);
            if (kayit == null)
                return NotFound();

            TarihleriKontrolEt(form);

            if (!ModelState.IsValid)
            {
                form.EvcilHayvanId = kayit.EvcilHayvanId;
                return View(form);
            }

            // kayıt başka bir hayvana taşınmasın diye EvcilHayvanId'ye dokunmuyorum
            kayit.AsiAdi = form.AsiAdi;
            kayit.YapildigiTarih = form.YapildigiTarih;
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

        private void TarihleriKontrolEt(AsiKaydi kayit)
        {
            if (kayit.YapildigiTarih > DateTime.Today)
                ModelState.AddModelError(nameof(AsiKaydi.YapildigiTarih), "Yapıldığı tarih ileri bir tarih olamaz");

            if (kayit.SonrakiDozTarihi != null && kayit.SonrakiDozTarihi <= kayit.YapildigiTarih)
                ModelState.AddModelError(nameof(AsiKaydi.SonrakiDozTarihi), "Sonraki doz, yapıldığı tarihten sonra olmalı");
        }
    }
}
