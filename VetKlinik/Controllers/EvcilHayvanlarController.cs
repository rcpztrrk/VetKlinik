using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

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
            return View(new EvcilHayvan { DogumTarihi = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Create([Bind("Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan hayvan)
        {
            // sahip formdan gelmiyor, giriş yapan kullanıcıdan alınıyor
            hayvan.SahipId = _userManager.GetUserId(User)!;
            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            TarihiKontrolEt(hayvan);

            if (!ModelState.IsValid)
                return View(hayvan);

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

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Tur,Irk,DogumTarihi,Kilo")] EvcilHayvan form)
        {
            if (id != form.Id)
                return BadRequest();

            var hayvan = await HayvanBul(id);
            if (hayvan == null)
                return NotFound();

            ModelState.Remove(nameof(EvcilHayvan.SahipId));
            TarihiKontrolEt(form);

            if (!ModelState.IsValid)
                return View(form);

            // sahip değişmesin diye alanları tek tek aktarıyorum
            hayvan.Ad = form.Ad;
            hayvan.Tur = form.Tur;
            hayvan.Irk = form.Irk;
            hayvan.DogumTarihi = form.DogumTarihi;
            hayvan.Kilo = form.Kilo;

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

        private void TarihiKontrolEt(EvcilHayvan hayvan)
        {
            if (hayvan.DogumTarihi > DateTime.Today)
                ModelState.AddModelError(nameof(EvcilHayvan.DogumTarihi), "Doğum tarihi ileri bir tarih olamaz");
        }
    }
}
