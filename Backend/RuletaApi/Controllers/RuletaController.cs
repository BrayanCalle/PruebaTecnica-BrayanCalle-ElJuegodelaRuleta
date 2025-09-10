using Microsoft.AspNetCore.Mvc;
using System;

namespace RuletaApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RuletaController : ControllerBase
    {
        [HttpGet("spin")]
        public IActionResult Spin()
        {
            // Generar un número aleatorio del 0 al 36
            Random rand = new Random();
            int numero = rand.Next(0, 37);

            // Asignar el color
            string color = (numero % 2 == 0) ? "negro" : "rojo";

            var resultado = new
            {
                Numero = numero,
                Color = color
            };

            return Ok(resultado);
        }
    }
}