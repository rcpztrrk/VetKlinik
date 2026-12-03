using System.Security.Claims;
using VetKlinik.Models;

namespace VetKlinik.Servisler
{
    public interface IHayvanServisi
    {
        IQueryable<EvcilHayvan> GorebilecegiHayvanlar(ClaimsPrincipal kullanici);
    }
}
