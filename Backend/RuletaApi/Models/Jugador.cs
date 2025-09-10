using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RuletaApi.Models
{
    public class Jugador
    {
        [Key]
        public int Id { get; set; }

        public string? Nombre { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Saldo { get; set; }
    }
}