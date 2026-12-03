using System.ComponentModel;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Servisler;

namespace VetKlinik.Mcp
{
    // Yapay zekâ asistanının çağırabildiği araçlar.
    // Description metinlerini asistan okur, hangi aracı ne zaman kullanacağına buna göre karar verir.
    [McpServerToolType]
    public class KlinikAraclari
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuServisi _randevuServisi;
        private readonly IHayvanServisi _hayvanServisi;

        public KlinikAraclari(ApplicationDbContext db, IRandevuServisi randevuServisi, IHayvanServisi hayvanServisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
            _hayvanServisi = hayvanServisi;
        }

        [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
        [Description("Klinikteki hizmetleri id, süre ve ücret bilgisiyle listeler.")]
        public async Task<List<HizmetDto>> HizmetleriListele()
        {
            return await _db.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto { Id = h.Id, Ad = h.Ad, SureDakika = h.SureDakika, Ucret = h.Ucret })
                .ToListAsync();
        }

        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Seçilen hizmet için o gün boş olan hekimleri ve saatlerini listeler.")]
        public async Task<List<UygunHekimDto>> UygunSaatler(
            [Description("Hizmetin id'si (hizmetleri_listele ile bulunur)")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd biçiminde")] DateOnly tarih)
        {
            return await _randevuServisi.UygunHekimleriGetir(hizmetId, tarih);
        }

        // kullanici parametresini asistan göndermez, token'dan gelir
        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Evcil hayvanın yapılmış aşılarını ve yaklaşan aşı tarihlerini döner.")]
        public async Task<List<AsiTakvimiDto>> AsiTakvimi(
            ClaimsPrincipal kullanici,
            [Description("Evcil hayvanın adı, örneğin Pamuk")] string hayvanAdi)
        {
            var hayvanlar = await HayvanlariBul(kullanici, hayvanAdi);
            return hayvanlar.Select(AsiTakvimiDto.Olustur).ToList();
        }

        [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
        [Description("Evcil hayvan için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse nedenini döner.")]
        public async Task<string> RandevuOlustur(
            ClaimsPrincipal kullanici,
            [Description("Evcil hayvanın adı")] string hayvanAdi,
            [Description("Hizmetin id'si")] int hizmetId,
            [Description("Hekimin id'si (uygun_saatler ile bulunur)")] int hekimId,
            [Description("Tarih ve saat, yyyy-MM-ddTHH:mm biçiminde")] DateTime tarihSaat)
        {
            var hayvanlar = await HayvanlariBul(kullanici, hayvanAdi);
            if (hayvanlar.Count == 0)
                return $"{hayvanAdi} adında kayıtlı bir hayvanınız yok.";
            if (hayvanlar.Count > 1)
                return $"{hayvanAdi} adında birden fazla hayvan var, randevuyu siteden alın.";

            var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var sonuc = await _randevuServisi.RandevuOlustur(kullaniciId, hayvanlar[0].Id, hizmetId, hekimId, tarihSaat);

            if (sonuc.Randevu == null)
                return "Randevu oluşturulamadı: " + sonuc.Hata;

            return $"Randevu talebi alındı (no: {sonuc.Randevu.Id}, {tarihSaat:dd.MM.yyyy HH:mm}). Durum: Bekliyor.";
        }

        // Ada göre arar ama sadece kullanıcının görebildiği hayvanlar içinde
        private async Task<List<Models.EvcilHayvan>> HayvanlariBul(ClaimsPrincipal kullanici, string ad)
        {
            var hayvanlar = await _hayvanServisi.GorebilecegiHayvanlar(kullanici).ToListAsync();

            return hayvanlar
                .Where(e => string.Equals(e.Ad, ad.Trim(), StringComparison.CurrentCultureIgnoreCase))
                .ToList();
        }
    }
}
