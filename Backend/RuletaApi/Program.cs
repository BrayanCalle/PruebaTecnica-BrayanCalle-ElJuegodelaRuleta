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

    // 2. Generar el número y determinar el color y la paridad ganadores
    Random rand = new Random();
    int numeroGanador = rand.Next(0, 37);

    // NUEVA LÓGICA: Generar el color de forma independiente
    string colorGanador;
    int colorAleatorio = rand.Next(0, 101); // Un número entre 0 y 100
    if (colorAleatorio <= 2) // 3% de probabilidad para el verde
    {
        colorGanador = "verde";
    }
    else if (colorAleatorio <= 51) // 49% de probabilidad para el rojo
    {
        colorGanador = "rojo";
    }
    else // 48% de probabilidad para el negro
    {
        colorGanador = "negro";
    }
    
    // La paridad sigue dependiendo del número
    string paridadGanadora = (numeroGanador == 0) ? "N/A" : ((numeroGanador % 2 == 0) ? "par" : "impar");

    // Lógica de ganancia
    decimal ganancia = 0;

    // Apuesta 1: Solo por color
    if (!string.IsNullOrEmpty(apuestaDto.ApuestaColor) && string.IsNullOrEmpty(apuestaDto.ApuestaParidad) && !apuestaDto.ApuestaNumero.HasValue)
    {
        if (apuestaDto.ApuestaColor.ToLower() == colorGanador)
        {
            ganancia = apuestaDto.Cantidad + (apuestaDto.Cantidad / 2);
        }
    }
    // Apuesta 2: Paridad y color
    else if (!string.IsNullOrEmpty(apuestaDto.ApuestaParidad) && !string.IsNullOrEmpty(apuestaDto.ApuestaColor) && !apuestaDto.ApuestaNumero.HasValue)
    {
        if (apuestaDto.ApuestaParidad.ToLower() == paridadGanadora && apuestaDto.ApuestaColor.ToLower() == colorGanador)
        {
            ganancia = apuestaDto.Cantidad + apuestaDto.Cantidad;
        }
    }
    // Apuesta 3: Número y color
    else if (apuestaDto.ApuestaNumero.HasValue && !string.IsNullOrEmpty(apuestaDto.ApuestaColor))
    {
        if (apuestaDto.ApuestaNumero.Value == numeroGanador && apuestaDto.ApuestaColor.ToLower() == colorGanador)
        {
            ganancia = apuestaDto.Cantidad + (apuestaDto.Cantidad * 3);
        }
    }
    
    // 3. Actualizar el saldo
    jugador.Saldo += ganancia;
    // await context.SaveChangesAsync();

    // 4. Devolver el resultado
    var resultado = new
    {
        NumeroGanador = numeroGanador,
        ColorGanador = colorGanador,
        ParidadGanadora = paridadGanadora,
        Ganancia = ganancia,
        SaldoActual = jugador.Saldo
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

    // Ahora sí, se devuelve el nombre y el saldo correctamente
    return Results.Created($"/api/jugador/saldo/{nuevoJugador.Id}", new { Id = nuevoJugador.Id, Nombre = nuevoJugador.Nombre, Saldo = nuevoJugador.Saldo });
})
.WithName("RegistrarJugador")
.WithOpenApi();

app.Run();