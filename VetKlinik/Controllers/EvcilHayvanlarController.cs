using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // Üye sadece kendi hayvanlarını yönetir, Admin hepsini yönetir, Veteriner sadece listeler
    [Authorize(Roles = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.VeterinerRol + "," + VeriTohumlayici.UyeRol)]
    public class EvcilHayvanlarController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;

        public EvcilHayvanlarController(ApplicationDbContext db, UserManager<IdentityUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var sorgu = _db.EvcilHayvanlar.Include(e => e.Sahip).AsQueryable();

            bool personelMi = User.IsInRole(VeriTohumlayici.AdminRol) || User.IsInRole(VeriTohumlayici.VeterinerRol);
            if (!personelMi)
            {
                var kullaniciId = _userManager.GetUserId(User);
                sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
            }

            var hayvanlar = await sorgu.OrderBy(e => e.Ad).ToListAsync();
            return View(hayvanlar);
        }

        // yeni hayvanı sadece üye ekler, sahibi kendisi olur
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public IActionResult Create()
        {
            return View(new HayvanFormVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Create(HayvanFormVM form)
        {
            if (!ModelState.IsValid)
                return View(form);

            var hayvan = new EvcilHayvan
            {
                Ad = form.Ad!,
                Tur = form.Tur!,
                Irk = form.Irk,
                DogumTarihi = form.DogumTarihi!.Value,
                Kilo = form.Kilo!.Value,
                SahipId = _userManager.GetUserId(User)!   // sahip formdan değil, giriş yapan kullanıcıdan
            };

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await HayvanBul(id);
            if (hayvan == null)
                return NotFound();

            return View(new HayvanFormVM
            {
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Edit(int id, HayvanFormVM form)
        {
            var hayvan = await HayvanBul(id);
            if (hayvan == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View(form);

            hayvan.Ad = form.Ad!;
            hayvan.Tur = form.Tur!;
            hayvan.Irk = form.Irk;
            hayvan.DogumTarihi = form.DogumTarihi!.Value;
            hayvan.Kilo = form.Kilo!.Value;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Bilgiler güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await HayvanBul(id);
            if (hayvan == null)
                return NotFound();

            return View(hayvan);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await HayvanBul(id);
            if (hayvan == null)
                return NotFound();

            bool randevusuVar = await _db.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = "Bu hayvana ait randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Evcil hayvan silindi.";
            return RedirectToAction(nameof(Index));
        }

        // Hayvanı getirir. Kayıt yoksa ya da başkasınınsa null döner,
        // böylece adres çubuğunda id değiştiren üye bir şey göremez.
        private async Task<EvcilHayvan?> HayvanBul(int id)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null)
                return null;

            if (!User.IsInRole(VeriTohumlayici.AdminRol) && hayvan.SahipId != _userManager.GetUserId(User))
                return null;

            return hayvan;
        }
    }
}
