using Microsoft.EntityFrameworkCore;
using RuletaApi;
using RuletaApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSwaggerGen();

// Agrega el contexto de la base de datos
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(
        builder =>
        {
            builder.WithOrigins("http://localhost:5173") // O la URL de tu frontend
                   .AllowAnyHeader()
                   .AllowAnyMethod();
        });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseHttpsRedirection();

// Endpoint para girar la ruleta
app.MapPost("/api/ruleta/spin", async (ApuestaDTO apuestaDto, ApplicationDbContext context) =>
{
    // 1. Obtener el jugador y validar el saldo
    var jugador = await context.Jugadores.FindAsync(apuestaDto.JugadorId);
    if (jugador == null)
    {
        return Results.NotFound("Jugador no encontrado.");
    }

    if (jugador.Saldo < apuestaDto.Cantidad)
    {
        return Results.BadRequest("Saldo insuficiente.");
    }

    // Descontar la apuesta inmediatamente
    jugador.Saldo -= apuestaDto.Cantidad;

    // 2. Generar el n�mero y color ganadores
    Random rand = new Random();
    int numeroGanador = rand.Next(0, 37);
    string colorGanador = (numeroGanador == 0) ? "verde" : ((numeroGanador % 2 == 0) ? "negro" : "rojo");

    // L�gica de ganancia
    decimal ganancia = 0;

    // Si la apuesta es por color
    if (!string.IsNullOrEmpty(apuestaDto.ApuestaColor) && apuestaDto.ApuestaColor.ToLower() == colorGanador)
    {
        // Gana la mitad del monto de su apuesta.
        ganancia = apuestaDto.Cantidad / 2;
    }

    // Si la apuesta es por pares o impares de un color
    else if (!string.IsNullOrEmpty(apuestaDto.ApuestaParidad) && !string.IsNullOrEmpty(apuestaDto.ApuestaColor))
    {
        bool esPar = (numeroGanador % 2 == 0);
        string paridadGanadora = esPar ? "par" : "impar";
        if (apuestaDto.ApuestaParidad.ToLower() == paridadGanadora && apuestaDto.ApuestaColor.ToLower() == colorGanador)
        {
            // Gana un monto igual a la cantidad apostada
            ganancia = apuestaDto.Cantidad;
        }
    }

    // Si la apuesta es a un n�mero y color espec�ficos
    else if (apuestaDto.ApuestaNumero.HasValue && !string.IsNullOrEmpty(apuestaDto.ApuestaColor))
    {
        if (apuestaDto.ApuestaNumero.Value == numeroGanador && apuestaDto.ApuestaColor.ToLower() == colorGanador)
        {
            // Gana el triple de la cantidad apostada
            ganancia = apuestaDto.Cantidad * 3;
        }
    }

    // 3. Actualizar el saldo pero no guardar en la base de datos
    jugador.Saldo += ganancia;
    //await context.SaveChangesAsync();

    // 4. Devolver el resultado
    var resultado = new
    {
        NumeroGanador = numeroGanador,
        ColorGanador = colorGanador,
        Ganancia = ganancia,
        SaldoActual = jugador.Saldo // Saldo actualizado temporalmente
    };
    return Results.Ok(resultado);
})
.WithName("GirarRuleta")
.WithOpenApi();

// Endpoint para obtener el saldo de un jugador
app.MapGet("/api/jugador/saldo/{id}", async (int id, ApplicationDbContext context) =>
{
    var jugador = await context.Jugadores.FindAsync(id);
    if (jugador == null)
    {
        return Results.NotFound("Jugador no encontrado.");
    }

    return Results.Ok(new { Saldo = jugador.Saldo });
})
.WithName("GetSaldoJugador")
.WithOpenApi();

// Endpoint para cargar el saldo de un jugador existente por nombre
app.MapGet("/api/jugador/cargar/{nombre}", async (string nombre, ApplicationDbContext context) =>
{
    var jugador = await context.Jugadores.FirstOrDefaultAsync(j => j.Nombre != null && j.Nombre.ToLower() == nombre.ToLower());
    if (jugador == null)
    {
        return Results.NotFound("Jugador no encontrado.");
    }
    return Results.Ok(new { Id = jugador.Id, Nombre = jugador.Nombre, Saldo = jugador.Saldo });
})
.WithName("CargarJugador")
.WithOpenApi();

// Endpoint para guardar el saldo
app.MapPost("/api/jugador/guardar", async (JugadorGuardarDTO guardarDto, ApplicationDbContext context) =>
{
    var jugador = await context.Jugadores.FindAsync(guardarDto.Id);
    if (jugador == null)
    {
        return Results.NotFound("Jugador no encontrado.");
    }

    jugador.Saldo = guardarDto.Saldo;
    await context.SaveChangesAsync();

    return Results.Ok("Saldo guardado exitosamente.");
})
.WithName("GuardarSaldo")
.WithOpenApi();

// Endpoint para listar todos los jugadores
app.MapGet("/api/jugador/lista", async (ApplicationDbContext context) =>
{
    var jugadores = await context.Jugadores.ToListAsync();
    return Results.Ok(jugadores);
})
.WithName("GetListaJugadores")
.WithOpenApi();

// Endpoint para registrar un jugador
app.MapPost("/api/jugador/registrar", async (JugadorRegistroDTO jugadorDto, ApplicationDbContext context) =>
{
    // Verificar si el jugador ya existe
    var jugadorExistente = await context.Jugadores.FirstOrDefaultAsync(j => j.Nombre != null && j.Nombre.ToLower() == (jugadorDto.Nombre ?? "").ToLower());
    if (jugadorExistente != null)
    {
        return Results.Conflict("Ya existe un jugador con este nombre.");
    }

    // Crear un nuevo jugador
    var nuevoJugador = new Jugador
    {
        Nombre = jugadorDto.Nombre,
        Saldo = 1000m // Saldo inicial de 1000
    };

    // Guardar el jugador en la base de datos
    context.Jugadores.Add(nuevoJugador);
    await context.SaveChangesAsync();

    return Results.Created($"/api/jugador/saldo/{nuevoJugador.Id}", new { Id = nuevoJugador.Id, Nombre = nuevoJugador.Nombre, Saldo = nuevoJugador.Saldo });
})
.WithName("RegistrarJugador")
.WithOpenApi();

app.Run();
