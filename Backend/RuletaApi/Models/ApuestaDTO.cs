namespace RuletaApi.Models
{
    public class ApuestaDTO
    {
        public int JugadorId { get; set; }
        public decimal Cantidad { get; set; }
        public string? ApuestaColor { get; set; }
        public int? ApuestaNumero { get; set; }
        public string? ApuestaParidad { get; set; } // "par" o "impar"
    }
}