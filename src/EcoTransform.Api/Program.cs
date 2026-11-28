using System.Security.Claims;
using System.Text;
using EcoTransform.Api.Data;
using EcoTransform.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Registrar los servicios en el contenedor de dependencias.

builder.Services.AddControllers();

// Documentación OpenAPI de la API (más información en https://aka.ms/aspnet/openapi).
builder.Services.AddOpenApi();

// Registrar el contexto de base de datos usando la cadena de conexión "EcoTransformDb" del appsettings.json.
builder.Services.AddDbContext<EcoTransformDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("EcoTransformDb")));

// Servicio que genera los tokens JWT al iniciar sesión.
builder.Services.AddScoped<TokenService>();

// Autenticación con JWT: la API valida el token que envía el cliente en cada solicitud.
var claveJwt = builder.Configuration["Jwt:Clave"]
    ?? throw new InvalidOperationException("Falta la configuración Jwt:Clave en appsettings.json.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            // Se valida quién emitió el token, para quién es, su vigencia y su firma.
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Emisor"],
            ValidAudience = builder.Configuration["Jwt:Audiencia"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt)),

            // Sin tolerancia extra: el token vence exactamente a la hora indicada.
            ClockSkew = TimeSpan.Zero,

            // Tipos de claim que usa [Authorize(Roles = "...")] para leer el rol y el nombre.
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name
        };
    });

// Habilita el uso de [Authorize] en los controladores.
builder.Services.AddAuthorization();

// CORS: permite que la aplicación Angular (ng serve en el puerto 4200) llame a la API.
builder.Services.AddCors(opciones =>
{
    opciones.AddPolicy("PermitirAngular", politica =>
        politica.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();
// Al arrancar, crea el administrador inicial si todavía no existe ningún usuario.
using (var alcance = app.Services.CreateScope())
{
    var contexto = alcance.ServiceProvider.GetRequiredService<EcoTransformDbContext>();
    InicializadorUsuarios.CrearAdministradorInicial(contexto);
}

// Configurar el pipeline de peticiones HTTP.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// El orden importa: CORS, luego autenticación (quién eres) y después autorización (qué puedes hacer).
app.UseCors("PermitirAngular");

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();