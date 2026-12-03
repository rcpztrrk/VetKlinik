namespace VetKlinik.Dtos
{
    // Bir günde boş saati olan hekim
    public class UygunHekimDto
    {
        public int HekimId { get; set; }
        public string Hekim { get; set; } = "";
        public List<string> Saatler { get; set; } = new();
    }
}
