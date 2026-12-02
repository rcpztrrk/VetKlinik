namespace VetKlinik.Dtos
{
    // Hekimin giriş hesabı bilgisi (KullaniciId) bilerek yok, dışarı verilmiyor
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = "";
        public string Uzmanlik { get; set; } = "";
        public string BaslangicSaati { get; set; } = "";
        public string BitisSaati { get; set; } = "";
        public List<string> Hizmetler { get; set; } = new();
    }
}
