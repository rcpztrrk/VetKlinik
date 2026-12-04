using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // Tek klinik var, sadece bilgileri ve çalışma saatleri düzenlenebiliyor
    [Authorize(Roles = VeriTohumlayici.AdminRol)]
    public class KlinikController : Controller
    {
        private readonly ApplicationDbContext _db;

        public KlinikController(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Edit()
        {
            var klinik = await _db.Klinikler.FirstAsync();

            return View(new KlinikFormVM
            {
                Ad = klinik.Ad,
                Adres = klinik.Adres,
                Telefon = klinik.Telefon,
                AcilisSaati = klinik.AcilisSaati,
                KapanisSaati = klinik.KapanisSaati
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(KlinikFormVM form)
        {
            if (!ModelState.IsValid)
                return View(form);

            var klinik = await _db.Klinikler.FirstAsync();
            klinik.Ad = form.Ad!;
            klinik.Adres = form.Adres;
            klinik.Telefon = form.Telefon;
            klinik.AcilisSaati = form.AcilisSaati!.Value;
            klinik.KapanisSaati = form.KapanisSaati!.Value;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction("Index", "Admin");
        }
    }
}
