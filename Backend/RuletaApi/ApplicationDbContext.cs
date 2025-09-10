using Microsoft.EntityFrameworkCore;
using RuletaApi.Models;

namespace RuletaApi
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Jugador> Jugadores { get; set; }
    }
}