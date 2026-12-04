using System.Security.Claims;
using VetKlinik.Dtos;
using VetKlinik.Models;

namespace VetKlinik.Servisler
{
    public interface IRandevuServisi
    {
        IQueryable<Randevu> GorebilecegiRandevular(ClaimsPrincipal kullanici);

        Task<List<TimeOnly>> UygunSaatleriGetir(int veterinerId, int hizmetId, DateOnly gun, int? haricRandevuId = null);

        Task<List<UygunHekimDto>> UygunHekimleriGetir(int hizmetId, DateOnly gun);

        Task<(Randevu? Randevu, string? Hata)> RandevuOlustur(
            string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);

        Task<List<HizmetRaporuDto>> HizmetRaporu();

        Task<string?> RandevuGuncelle(int randevuId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic);

        Task<string?> RandevuSil(int randevuId, bool adminMi);

        Task<string?> DurumDegistir(int randevuId, RandevuDurumu yeniDurum);

        Task<string?> MuayeneyiTamamla(int randevuId, string? muayeneNotu);
    }
}
