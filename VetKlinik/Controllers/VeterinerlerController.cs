using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = VeriTohumlayici.AdminRol)]
    public class VeterinerlerController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _kullaniciYoneticisi;

        public VeterinerlerController(ApplicationDbContext db, UserManager<IdentityUser> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // Hekim listesini herkes görebilir
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var hekimler = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View(hekimler);
        }

        public async Task<IActionResult> Create()
        {
            await HizmetleriHazirla();
            return View(new VeterinerEkleVM { BaslangicSaati = new TimeOnly(9, 0), BitisSaati = new TimeOnly(17, 0) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerEkleVM form)
        {
            if (!ModelState.IsValid)
            {
                await HizmetleriHazirla();
                return View(form);
            }

            // hekimin sisteme giriş yapacağı hesap (Veteriner rolü)
            var kullanici = new IdentityUser { UserName = form.Email, Email = form.Email, EmailConfirmed = true };
            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, form.Sifre!);
            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);
                await HizmetleriHazirla();
                return View(form);
            }
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, VeriTohumlayici.VeterinerRol);

            var veteriner = new Veteriner
            {
                AdSoyad = form.AdSoyad!,
                Uzmanlik = form.Uzmanlik!,
                BaslangicSaati = form.BaslangicSaati!.Value,
                BitisSaati = form.BitisSaati!.Value,
                KullaniciId = kullanici.Id,
                Hizmetler = await _db.Hizmetler.Where(h => form.HizmetIdleri.Contains(h.Id)).ToListAsync()
            };

            _db.Veterinerler.Add(veteriner);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Hekim eklendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            await HizmetleriHazirla();
            return View(new VeterinerFormVM
            {
                AdSoyad = veteriner.AdSoyad,
                Uzmanlik = veteriner.Uzmanlik,
                BaslangicSaati = veteriner.BaslangicSaati,
                BitisSaati = veteriner.BitisSaati,
                HizmetIdleri = veteriner.Hizmetler.Select(h => h.Id).ToList()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormVM form)
        {
            if (!ModelState.IsValid)
            {
                await HizmetleriHazirla();
                return View(form);
            }

            var kayitli = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
            if (kayitli == null)
                return NotFound();

            kayitli.AdSoyad = form.AdSoyad!;
            kayitli.Uzmanlik = form.Uzmanlik!;
            kayitli.BaslangicSaati = form.BaslangicSaati!.Value;
            kayitli.BitisSaati = form.BitisSaati!.Value;

            // hizmet seçimlerini yenile
            kayitli.Hizmetler.Clear();
            var hizmetler = await _db.Hizmetler.Where(h => form.HizmetIdleri.Contains(h.Id)).ToListAsync();
            kayitli.Hizmetler.AddRange(hizmetler);

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Hekim bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            return View(veteriner);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veteriner = await _db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
                return NotFound();

            if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
            {
                TempData["Hata"] = "Bu hekimin randevuları olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            string? kullaniciId = veteriner.KullaniciId;
            _db.Veterinerler.Remove(veteriner);
            await _db.SaveChangesAsync();

            // hekimin giriş hesabını da sil
            if (kullaniciId != null)
            {
                var kullanici = await _kullaniciYoneticisi.FindByIdAsync(kullaniciId);
                if (kullanici != null)
                    await _kullaniciYoneticisi.DeleteAsync(kullanici);
            }

            TempData["Mesaj"] = "Hekim silindi.";
            return RedirectToAction(nameof(Index));
        }

        // Formdaki onay kutuları için tüm hizmetler
        private async Task HizmetleriHazirla()
        {
            ViewBag.Hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        }
    }
}
