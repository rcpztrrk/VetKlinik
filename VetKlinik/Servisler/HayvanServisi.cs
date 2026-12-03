using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Servisler
{
    public class HayvanServisi : IHayvanServisi
    {
        private readonly ApplicationDbContext _db;

        public HayvanServisi(ApplicationDbContext db)
        {
            _db = db;
        }

        // Admin ve hekim tüm hayvanları, üye sadece kendi hayvanlarını görür
        public IQueryable<EvcilHayvan> GorebilecegiHayvanlar(ClaimsPrincipal kullanici)
        {
            var sorgu = _db.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (kullanici.IsInRole(VeriTohumlayici.AdminRol) || kullanici.IsInRole(VeriTohumlayici.VeterinerRol))
                return sorgu;

            var kullaniciId = kullanici.FindFirstValue(ClaimTypes.NameIdentifier);
            return sorgu.Where(e => e.SahipId == kullaniciId);
        }
    }
}
