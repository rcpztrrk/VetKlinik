using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private const string Personel = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.VeterinerRol;

        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RandevuServisi _randevuServisi;

        public RandevularController(ApplicationDbContext db, UserManager<IdentityUser> userManager, RandevuServisi randevuServisi)
        {
            _db = db;
            _userManager = userManager;
            _randevuServisi = randevuServisi;
        }

        // Üye kendi hayvanlarının, hekim kendisinin, admin tüm randevuları görür
        public async Task<IActionResult> Index()
        {
            var kullaniciId = _userManager.GetUserId(User);

            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .AsQueryable();

            if (User.IsInRole(VeriTohumlayici.VeterinerRol))
                sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
            else if (!User.IsInRole(VeriTohumlayici.AdminRol))
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);

            var randevular = await sorgu.OrderByDescending(r => r.Tarih).ToListAsync();
            return View(randevular);
        }

        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Create()
        {
            var kullaniciId = _userManager.GetUserId(User);
            if (!await _db.EvcilHayvanlar.AnyAsync(e => e.SahipId == kullaniciId))
            {
                TempData["Hata"] = "Randevu almak için önce evcil hayvanınızı eklemelisiniz.";
                return RedirectToAction("Index", "EvcilHayvanlar");
            }

            var form = new RandevuFormu();
            await ListeleriHazirla(form);
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Create(RandevuFormu form)
        {
            if (ModelState.IsValid)
            {
                if (!TimeOnly.TryParseExact(form.Saat, "HH:mm", out var saat))
                {
                    ModelState.AddModelError(nameof(RandevuFormu.Saat), "Geçerli bir saat seçin");
                }
                else
                {
                    var baslangic = DateOnly.FromDateTime(form.Tarih).ToDateTime(saat);
                    var sonuc = await _randevuServisi.RandevuOlustur(
                        _userManager.GetUserId(User)!, form.EvcilHayvanId, form.HizmetId, form.VeterinerId, baslangic);

                    if (sonuc.Hata == null)
                    {
                        TempData["Mesaj"] = "Randevu talebiniz alındı, onay bekleniyor.";
                        return RedirectToAction(nameof(Index));
                    }

                    ModelState.AddModelError("", sonuc.Hata);
                }
            }

            await ListeleriHazirla(form);
            return View(form);
        }

        // Randevu detayı ve muayene notu. Herkes sadece kendisiyle ilgili randevuyu açabilir.
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Onayla(int id)
        {
            return await DurumuDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Reddet(int id)
        {
            return await DurumuDegistir(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");
        }

        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Muayene(int id)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Muayene(int id, string? muayeneNotu)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            if (muayeneNotu != null && muayeneNotu.Length > 1000)
            {
                ModelState.AddModelError("", "Muayene notu en fazla 1000 karakter olabilir.");
                return View(randevu);
            }

            var hata = await _randevuServisi.MuayeneyiTamamla(id, muayeneNotu);
            if (hata != null)
            {
                ModelState.AddModelError("", hata);
                return View(randevu);
            }

            TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> DurumuDegistir(int id, RandevuDurumu yeniDurum, string mesaj)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            var hata = await _randevuServisi.DurumDegistir(id, yeniDurum);
            if (hata == null)
                TempData["Mesaj"] = mesaj;
            else
                TempData["Hata"] = hata;

            return RedirectToAction(nameof(Index));
        }

        // Randevuyu getirir. Admin hepsini, hekim kendisine geleni, üye kendi hayvanınınkini görebilir.
        // Yetkisi yoksa null döner, böylece adres çubuğunda id değiştirmek işe yaramaz.
        private async Task<Randevu?> RandevuBul(int id)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
                return null;

            var kullaniciId = _userManager.GetUserId(User);

            if (User.IsInRole(VeriTohumlayici.AdminRol))
                return randevu;
            if (User.IsInRole(VeriTohumlayici.VeterinerRol) && randevu.Veteriner!.KullaniciId == kullaniciId)
                return randevu;
            if (User.IsInRole(VeriTohumlayici.UyeRol) && randevu.EvcilHayvan!.SahipId == kullaniciId)
                return randevu;

            return null;
        }

        // Formda hizmet seçilince çağrılır: o hizmeti veren hekimler (JSON)
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Hekimler(int hizmetId)
        {
            var hekimler = await _db.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .OrderBy(v => v.AdSoyad)
                .Select(v => new { id = v.Id, adSoyad = v.AdSoyad })
                .ToListAsync();

            return Json(hekimler);
        }

        // Formda hekim ve tarih seçilince çağrılır: boş saatler (JSON)
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateOnly tarih)
        {
            var saatler = await _randevuServisi.UygunSaatleriGetir(veterinerId, hizmetId, tarih);
            return Json(saatler.Select(s => s.ToString("HH:mm")));
        }

        // Açılır listeleri doldurur. Form hatayla geri dönerse seçilenler kaybolmasın diye
        // hekim ve saat listeleri de seçili hizmete/hekime göre dolduruluyor.
        private async Task ListeleriHazirla(RandevuFormu form)
        {
            var kullaniciId = _userManager.GetUserId(User);

            var hayvanlar = await _db.EvcilHayvanlar.Where(e => e.SahipId == kullaniciId).OrderBy(e => e.Ad).ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");

            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:0.##} TL)" }), "Id", "Ad");

            var hekimler = await _db.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == form.HizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            ViewBag.Hekimler = new SelectList(hekimler, "Id", "AdSoyad");

            var saatler = new List<string>();
            if (form.VeterinerId > 0 && form.HizmetId > 0)
            {
                var uygunlar = await _randevuServisi.UygunSaatleriGetir(form.VeterinerId, form.HizmetId, DateOnly.FromDateTime(form.Tarih));
                saatler = uygunlar.Select(s => s.ToString("HH:mm")).ToList();
            }
            ViewBag.Saatler = new SelectList(saatler);
        }
    }
}
