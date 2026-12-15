using System.Security.Claims;
using System.Text;
using EcoTransform.Api.Data;
using EcoTransform.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Registrar los servicios en el contenedor de dependencias.

builder.Services.AddControllers();

// Documentación OpenAPI de la API. Se declara el esquema de seguridad JWT
// para que Swagger UI muestre el botón "Authorize" donde se pega el token.
builder.Services.AddOpenApi(opciones =>
{
    opciones.AddDocumentTransformer((documento, contexto, cancelacion) =>
    {
        // Define el esquema "Bearer" (token JWT en el encabezado Authorization).
        documento.Components ??= new OpenApiComponents();
        documento.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        documento.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Pegue solo el token que devuelve api/auth/login."
        };

        // Indica que las operaciones pueden usar ese esquema
        // (el login sigue siendo anónimo en la API).
        documento.Security ??= new List<OpenApiSecurityRequirement>();
        documento.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", documento)] = new List<string>()
        });

        return Task.CompletedTask;
    });
});

// Registrar el contexto de base de datos usando la cadena de conexión "EcoTransformDb" del appsettings.json.
builder.Services.AddDbContext<EcoTransformDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("EcoTransformDb")));

// Servicio que genera los tokens JWT al iniciar sesión.
builder.Services.AddScoped<TokenService>();
// Servicio que envía los correos de recuperación de contraseña.
builder.Services.AddScoped<CorreoService>();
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
    // Documento OpenAPI en /openapi/v1.json.
    app.MapOpenApi();

    // Interfaz Swagger UI en /swagger, que lee el documento anterior.
    app.UseSwaggerUI(opciones =>
    {
        opciones.SwaggerEndpoint("/openapi/v1.json", "EcoTransform API v1");
    });
}

app.UseHttpsRedirection();

// El orden importa: CORS, luego autenticación (quién eres) y después autorización (qué puedes hacer).
app.UseCors("PermitirAngular");

app.UseAuthentication();

// Con clave temporal solo se permite api/auth hasta que el usuario cree su contraseña.
app.Use(async (contexto, siguiente) =>
{
    var idTexto = contexto.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    if (int.TryParse(idTexto, out var id) && !contexto.Request.Path.StartsWithSegments("/api/auth"))
    {
        var db = contexto.RequestServices.GetRequiredService<EcoTransformDbContext>();

        if (await db.Usuarios.AnyAsync(u => u.Id == id && u.DebeCambiarContrasena))
        {
            contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
            await contexto.Response.WriteAsJsonAsync(new { mensaje = "Debe crear su contraseña antes de continuar." });
            return;
        }
    }

    await siguiente(contexto);
});

app.UseAuthorization();

app.MapControllers();

app.Run();