namespace Infrastructure
{
    public class RutaDto
    {
        public string Id { get; set; } = string.Empty;
        public string Origen { get; set; } = string.Empty;
        public string Destino { get; set; } = string.Empty;
        public int Tiempo { get; set; }
    }

}