using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Servisler;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize]
    public class RandevularController : Controller
    {
        private const string Personel = VeriTohumlayici.AdminRol + "," + VeriTohumlayici.VeterinerRol;
        private const string UyeVeAdmin = VeriTohumlayici.UyeRol + "," + VeriTohumlayici.AdminRol;

        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IRandevuServisi _randevuServisi;

        public RandevularController(ApplicationDbContext db, UserManager<IdentityUser> userManager, IRandevuServisi randevuServisi)
        {
            _db = db;
            _userManager = userManager;
            _randevuServisi = randevuServisi;
        }

        // Üye kendi hayvanlarının, hekim kendisinin, admin tüm randevuları görür
        public async Task<IActionResult> Index()
        {
            var randevular = await _randevuServisi.GorebilecegiRandevular(User)
                .OrderByDescending(r => r.Tarih)
                .ToListAsync();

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

            var form = new RandevuAlVM { Tarih = DateTime.Today.AddDays(1) };
            await ListeleriHazirla(form, kullaniciId!);
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = VeriTohumlayici.UyeRol)]
        public async Task<IActionResult> Create(RandevuAlVM form)
        {
            var baslangic = BaslangicOku(form);

            if (ModelState.IsValid)
            {
                var sonuc = await _randevuServisi.RandevuOlustur(
                    _userManager.GetUserId(User)!, form.EvcilHayvanId!.Value, form.HizmetId!.Value, form.VeterinerId!.Value, baslangic);

                if (sonuc.Hata == null)
                {
                    TempData["Mesaj"] = "Randevu talebiniz alındı, onay bekleniyor.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, sonuc.Hata);
            }

            await ListeleriHazirla(form, _userManager.GetUserId(User)!);
            return View(form);
        }

        [Authorize(Roles = UyeVeAdmin)]
        public async Task<IActionResult> Edit(int id)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["Hata"] = "Sadece bekleyen randevular düzenlenebilir.";
                return RedirectToAction(nameof(Index));
            }

            var form = new RandevuAlVM
            {
                EvcilHayvanId = randevu.EvcilHayvanId,
                HizmetId = randevu.HizmetId,
                VeterinerId = randevu.VeterinerId,
                Tarih = randevu.Tarih.Date,
                Saat = randevu.Tarih.ToString("HH:mm")
            };
            await ListeleriHazirla(form, randevu.EvcilHayvan!.SahipId, id);
            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = UyeVeAdmin)]
        public async Task<IActionResult> Edit(int id, RandevuAlVM form)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            var sahipId = randevu.EvcilHayvan!.SahipId;
            var baslangic = BaslangicOku(form);

            if (ModelState.IsValid)
            {
                var hata = await _randevuServisi.RandevuGuncelle(
                    id, form.EvcilHayvanId!.Value, form.HizmetId!.Value, form.VeterinerId!.Value, baslangic);

                if (hata == null)
                {
                    TempData["Mesaj"] = "Randevu güncellendi.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, hata);
            }

            await ListeleriHazirla(form, sahipId, id);
            return View(form);
        }

        [Authorize(Roles = UyeVeAdmin)]
        public async Task<IActionResult> Delete(int id)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            return View(randevu);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = UyeVeAdmin)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var randevu = await RandevuBul(id);
            if (randevu == null)
                return NotFound();

            var hata = await _randevuServisi.RandevuSil(id, User.IsInRole(VeriTohumlayici.AdminRol));
            if (hata == null)
                TempData["Mesaj"] = "Randevu silindi.";
            else
                TempData["Hata"] = hata;

            return RedirectToAction(nameof(Index));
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

            return View(new MuayeneVM { Randevu = randevu, MuayeneNotu = randevu.MuayeneNotu });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Personel)]
        public async Task<IActionResult> Muayene(int id, MuayeneVM form)
        {
            form.Randevu = await RandevuBul(id);
            if (form.Randevu == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View(form);

            var hata = await _randevuServisi.MuayeneyiTamamla(id, form.MuayeneNotu);
            if (hata != null)
            {
                ModelState.AddModelError(string.Empty, hata);
                return View(form);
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

        // Randevuyu getirir. Kullanıcının yetkisi yoksa null döner,
        // böylece adres çubuğunda id değiştirmek işe yaramaz.
        private async Task<Randevu?> RandevuBul(int id)
        {
            return await _randevuServisi.GorebilecegiRandevular(User).FirstOrDefaultAsync(r => r.Id == id);
        }

        // Formdaki tarih ve saati birleştirir, saat geçersizse hata ekler
        private DateTime BaslangicOku(RandevuAlVM form)
        {
            if (form.Tarih == null || form.Saat == null)
                return default;   // boş alan hatasını [Required] zaten verdi

            if (!TimeOnly.TryParseExact(form.Saat, "HH:mm", out var saat))
                ModelState.AddModelError(nameof(RandevuAlVM.Saat), "Geçerli bir saat seçin.");

            return DateOnly.FromDateTime(form.Tarih.Value).ToDateTime(saat);
        }

        // Formda hizmet seçilince çağrılır: o hizmeti veren hekimler (JSON)
        [Authorize(Roles = UyeVeAdmin)]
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
        [Authorize(Roles = UyeVeAdmin)]
        public async Task<IActionResult> UygunSaatler(int veterinerId, int hizmetId, DateOnly tarih, int? haricRandevuId)
        {
            var saatler = await _randevuServisi.UygunSaatleriGetir(veterinerId, hizmetId, tarih, haricRandevuId);
            return Json(saatler.Select(s => s.ToString("HH:mm")));
        }

        // Açılır listeleri doldurur. Form hatayla geri dönerse seçilenler kaybolmasın diye
        // hekim ve saat listeleri de seçili hizmete/hekime göre dolduruluyor.
        private async Task ListeleriHazirla(RandevuAlVM form, string sahipId, int? randevuId = null)
        {
            ViewBag.RandevuId = randevuId;

            var hayvanlar = await _db.EvcilHayvanlar.Where(e => e.SahipId == sahipId).OrderBy(e => e.Ad).ToListAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");

            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            ViewBag.Hizmetler = new SelectList(hizmetler.Select(h => new { h.Id, Ad = $"{h.Ad} ({h.SureDakika} dk, {h.Ucret:0.##} TL)" }), "Id", "Ad");

            var hekimler = await _db.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == form.HizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            ViewBag.Hekimler = new SelectList(hekimler, "Id", "AdSoyad");

            var saatler = new List<string>();
            if (form.VeterinerId != null && form.HizmetId != null && form.Tarih != null)
            {
                var uygunlar = await _randevuServisi.UygunSaatleriGetir(form.VeterinerId.Value, form.HizmetId.Value, DateOnly.FromDateTime(form.Tarih.Value), randevuId);
                saatler = uygunlar.Select(s => s.ToString("HH:mm")).ToList();
            }
            ViewBag.Saatler = new SelectList(saatler);
        }
    }
}
