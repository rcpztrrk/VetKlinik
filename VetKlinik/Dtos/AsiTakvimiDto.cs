using VetKlinik.Models;

namespace VetKlinik.Dtos
{
    public class AsiDto
    {
        public string AsiAdi { get; set; } = "";
        public DateOnly YapildigiTarih { get; set; }
        public DateOnly? SonrakiDoz { get; set; }
    }

    // Bir hayvanın yapılmış aşıları ve yaklaşan dozları
    public class AsiTakvimiDto
    {
        public string Hayvan { get; set; } = "";
        public List<AsiDto> Gecmis { get; set; } = new();
        public List<AsiDto> Yaklasan { get; set; } = new();

        public static AsiTakvimiDto Olustur(EvcilHayvan hayvan)
        {
            var asilar = hayvan.AsiKayitlari
                .OrderBy(a => a.YapildigiTarih)
                .Select(a => new AsiDto
                {
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = DateOnly.FromDateTime(a.YapildigiTarih),
                    SonrakiDoz = a.SonrakiDozTarihi == null ? null : DateOnly.FromDateTime(a.SonrakiDozTarihi.Value)
                })
                .ToList();

            var bugun = DateOnly.FromDateTime(DateTime.Today);

            return new AsiTakvimiDto
            {
                Hayvan = hayvan.Ad,
                Gecmis = asilar,
                Yaklasan = asilar.Where(a => a.SonrakiDoz >= bugun).OrderBy(a => a.SonrakiDoz).ToList()
            };
        }
    }
}
