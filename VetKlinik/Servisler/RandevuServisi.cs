using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Servisler
{
    // Randevu kuralları burada toplandı. MVC sayfaları, REST API ve MCP aynı sınıfı kullanıyor.
    public class RandevuServisi : IRandevuServisi
    {
        // randevu saatleri 15 dakikalık aralıklarla veriliyor
        public const int AralikDakika = 15;

        private readonly ApplicationDbContext _db;

        public RandevuServisi(ApplicationDbContext db)
        {
            _db = db;
        }

        // Kullanıcının görmeye yetkili olduğu randevular:
        // admin hepsini, hekim kendisine gelenleri, üye kendi hayvanlarınınkini görür.
        public IQueryable<Randevu> GorebilecegiRandevular(ClaimsPrincipal kullanici)
        {
            var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);

            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Include(r => r.Veteriner)
                .AsQueryable();

            if (kullanici.IsInRole(VeriTohumlayici.AdminRol))
                return sorgu;
            if (kullanici.IsInRole(VeriTohumlayici.VeterinerRol))
                return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);

            return sorgu.Where(r => r.EvcilHayvan!.SahipId == kullaniciId);
        }

        // Seçilen gün için hekimin boş olduğu başlangıç saatlerini döner.
        // haricRandevuId: düzenlenen randevu kendi kendisiyle çakışmasın diye hesaba katılmaz.
        public async Task<List<TimeOnly>> UygunSaatleriGetir(int veterinerId, int hizmetId, DateOnly gun, int? haricRandevuId = null)
        {
            var saatler = new List<TimeOnly>();

            var veteriner = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);

            if (veteriner == null || hizmet == null)
                return saatler;

            // hekim bu hizmeti vermiyorsa boş liste
            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
                return saatler;

            // hem kliniğin hem hekimin açık olduğu saat aralığı
            var klinik = await _db.Klinikler.FirstAsync();
            int baslangicDk = Math.Max(Dakika(klinik.AcilisSaati), Dakika(veteriner.BaslangicSaati));
            int bitisDk = Math.Min(Dakika(klinik.KapanisSaati), Dakika(veteriner.BitisSaati));

            var randevular = await GununRandevulari(veterinerId, gun, haricRandevuId);

            // hizmet bitmeden mesai bitmeyecek şekilde saatleri tek tek dene
            for (int dk = baslangicDk; dk + hizmet.SureDakika <= bitisDk; dk += AralikDakika)
            {
                var saat = new TimeOnly(dk / 60, dk % 60);
                var baslangic = gun.ToDateTime(saat);

                if (baslangic <= DateTime.Now)
                    continue;   // geçmiş saat

                if (!Cakisiyor(randevular, baslangic, hizmet.SureDakika))
                    saatler.Add(saat);
            }

            return saatler;
        }

        // Hizmeti veren ve o gün boş saati olan hekimler
        public async Task<List<UygunHekimDto>> UygunHekimleriGetir(int hizmetId, DateOnly gun)
        {
            var hekimler = await _db.Veterinerler
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            var sonuc = new List<UygunHekimDto>();
            foreach (var hekim in hekimler)
            {
                var saatler = await UygunSaatleriGetir(hekim.Id, hizmetId, gun);
                if (saatler.Count > 0)
                {
                    sonuc.Add(new UygunHekimDto
                    {
                        HekimId = hekim.Id,
                        Hekim = hekim.AdSoyad,
                        Saatler = saatler.Select(s => s.ToString("HH:mm")).ToList()
                    });
                }
            }

            return sonuc;
        }

        // Yeni randevu oluşturur. Başarılıysa randevuyu, değilse hata mesajını döner.
        public async Task<(Randevu? Randevu, string? Hata)> RandevuOlustur(
            string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            var hayvan = await _db.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null || hayvan.SahipId != sahipId)
                return (null, "Evcil hayvan bulunamadı.");

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (null, "Hizmet bulunamadı.");

            // mesai, geçmiş saat ve çakışma kontrolleri UygunSaatleriGetir içinde yapılıyor
            var uygunSaatler = await UygunSaatleriGetir(veterinerId, hizmetId, DateOnly.FromDateTime(baslangic));
            if (!uygunSaatler.Contains(TimeOnly.FromDateTime(baslangic)))
                return (null, await NedenUygunDegil(veterinerId, hizmet, baslangic, null));

            if (await HayvanCakisiyor(evcilHayvanId, baslangic, hizmet.SureDakika, null))
                return (null, "Evcil hayvanın bu saatte başka bir randevusu var.");

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                Tarih = baslangic,
                SureDakika = hizmet.SureDakika,   // o anki süre ve ücret saklanıyor
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();
            return (randevu, null);
        }

        // Hizmet türüne göre randevu sayısı ve ciro (reddedilenler hariç).
        // SQLite decimal toplamayı desteklemediği için gruplama bellekte yapılıyor.
        public async Task<List<HizmetRaporuDto>> HizmetRaporu()
        {
            var randevular = await _db.Randevular
                .Include(r => r.Hizmet)
                .Where(r => r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            return randevular
                .GroupBy(r => r.Hizmet!.Ad)
                .Select(g => new HizmetRaporuDto
                {
                    Hizmet = g.Key,
                    RandevuSayisi = g.Count(),
                    Ciro = g.Sum(r => r.Ucret)
                })
                .OrderByDescending(x => x.Ciro)
                .ToList();
        }

        // Bekleyen randevuyu değiştirir. Başarılıysa null, değilse hata mesajı döner.
        public async Task<string?> RandevuGuncelle(int randevuId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
                return "Randevu bulunamadı.";
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return "Sadece bekleyen randevular düzenlenebilir.";

            // hayvan değişebilir ama aynı kişinin hayvanı olmalı
            var hayvan = await _db.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null || hayvan.SahipId != randevu.EvcilHayvan!.SahipId)
                return "Evcil hayvan bulunamadı.";

            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return "Hizmet bulunamadı.";

            var uygunSaatler = await UygunSaatleriGetir(veterinerId, hizmetId, DateOnly.FromDateTime(baslangic), randevuId);
            if (!uygunSaatler.Contains(TimeOnly.FromDateTime(baslangic)))
                return await NedenUygunDegil(veterinerId, hizmet, baslangic, randevuId);

            if (await HayvanCakisiyor(evcilHayvanId, baslangic, hizmet.SureDakika, randevuId))
                return "Evcil hayvanın bu saatte başka bir randevusu var.";

            randevu.EvcilHayvanId = evcilHayvanId;
            randevu.HizmetId = hizmetId;
            randevu.VeterinerId = veterinerId;
            randevu.Tarih = baslangic;
            randevu.SureDakika = hizmet.SureDakika;
            randevu.Ucret = hizmet.Ucret;

            await _db.SaveChangesAsync();
            return null;
        }

        // Üye sadece bekleyen randevusunu silebilir. Tamamlanan randevuyu admin de silemez,
        // muayene geçmişi kaybolmasın.
        public async Task<string?> RandevuSil(int randevuId, bool adminMi)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return "Randevu bulunamadı.";
            if (randevu.Durum == RandevuDurumu.Tamamlandi)
                return "Tamamlanmış randevu silinemez.";
            if (!adminMi && randevu.Durum != RandevuDurumu.Bekliyor)
                return "Sadece bekleyen randevunuzu silebilirsiniz.";

            _db.Randevular.Remove(randevu);
            await _db.SaveChangesAsync();
            return null;
        }

        // Bekleyen randevuyu onaylar ya da reddeder. Başarılıysa null, değilse hata mesajı döner.
        public async Task<string?> DurumDegistir(int randevuId, RandevuDurumu yeniDurum)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return "Randevu bulunamadı.";

            if (yeniDurum != RandevuDurumu.Onaylandi && yeniDurum != RandevuDurumu.Reddedildi)
                return "Geçersiz durum.";

            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return "Sadece bekleyen randevular onaylanabilir veya reddedilebilir.";

            randevu.Durum = yeniDurum;
            await _db.SaveChangesAsync();
            return null;
        }

        // Onaylı randevuya muayene notu yazar ve randevuyu tamamlar.
        // Tamamlanmış randevunun notu da sonradan düzeltilebilir.
        public async Task<string?> MuayeneyiTamamla(int randevuId, string? muayeneNotu)
        {
            var randevu = await _db.Randevular.FindAsync(randevuId);
            if (randevu == null)
                return "Randevu bulunamadı.";

            if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
                return "Sadece onaylanmış randevulara muayene notu yazılabilir.";

            if (string.IsNullOrWhiteSpace(muayeneNotu))
                return "Muayene notu boş olamaz.";

            randevu.MuayeneNotu = muayeneNotu.Trim();
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _db.SaveChangesAsync();
            return null;
        }

        // Seçilen saatin neden uygun olmadığını kullanıcıya açıklar
        private async Task<string> NedenUygunDegil(int veterinerId, Hizmet hizmet, DateTime baslangic, int? haricRandevuId)
        {
            if (baslangic <= DateTime.Now)
                return "Geçmiş bir saate randevu alınamaz.";

            var veteriner = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
                return "Hekim bulunamadı.";
            if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
                return "Seçilen hekim bu hizmeti vermiyor.";

            var randevular = await GununRandevulari(veterinerId, DateOnly.FromDateTime(baslangic), haricRandevuId);
            if (Cakisiyor(randevular, baslangic, hizmet.SureDakika))
                return "Seçilen saat hekimin başka bir randevusuyla çakışıyor.";

            return $"Seçilen saat mesai dışında kalıyor ya da {AralikDakika} dakikalık randevu saatlerinden biri değil.";
        }

        // Reddedilenler hariç, hekimin o günkü randevuları
        private async Task<List<Randevu>> GununRandevulari(int veterinerId, DateOnly gun, int? haricRandevuId)
        {
            var gunBasi = gun.ToDateTime(TimeOnly.MinValue);
            var ertesiGun = gunBasi.AddDays(1);

            return await _db.Randevular
                .Where(r => r.VeterinerId == veterinerId
                         && r.Id != haricRandevuId
                         && r.Durum != RandevuDurumu.Reddedildi
                         && r.Tarih >= gunBasi && r.Tarih < ertesiGun)
                .ToListAsync();
        }

        // Aynı hayvan aynı saatte iki farklı hekimden randevu alamasın
        private async Task<bool> HayvanCakisiyor(int evcilHayvanId, DateTime baslangic, int sureDakika, int? haricRandevuId)
        {
            var randevular = await _db.Randevular
                .Where(r => r.EvcilHayvanId == evcilHayvanId
                         && r.Id != haricRandevuId
                         && r.Durum != RandevuDurumu.Reddedildi)
                .ToListAsync();

            return Cakisiyor(randevular, baslangic, sureDakika);
        }

        // İki zaman aralığı çakışıyor mu? (yeni başlangıç < eski bitiş VE eski başlangıç < yeni bitiş)
        private static bool Cakisiyor(List<Randevu> randevular, DateTime baslangic, int sureDakika)
        {
            var bitis = baslangic.AddMinutes(sureDakika);

            return randevular.Any(r => baslangic < r.Tarih.AddMinutes(r.SureDakika)
                                    && r.Tarih < bitis);
        }

        private static int Dakika(TimeOnly saat)
        {
            return saat.Hour * 60 + saat.Minute;
        }
    }
}
