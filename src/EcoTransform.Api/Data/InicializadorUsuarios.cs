using EcoTransform.Api.Entities;
using Microsoft.AspNetCore.Identity;

namespace EcoTransform.Api.Data;

/// <summary>
/// Crea el primer usuario administrador cuando la tabla Usuarios está vacía.
/// Así el sistema siempre tiene una cuenta ADM con la que iniciar sesión.
/// </summary>
public static class InicializadorUsuarios
{
    // Credenciales iniciales de desarrollo (cambiar la contraseña tras el primer ingreso).
    private const string CorreoAdmin = "admin@ecotransform.com";
    private const string ContrasenaAdmin = "Admin12345*";

    /// <summary>
    /// Inserta el administrador inicial solo si no existe ningún usuario.
    /// </summary>
    /// <param name="contexto">Contexto de base de datos de EcoTransform.</param>
    public static void CrearAdministradorInicial(EcoTransformDbContext contexto)
    {
        // Si ya hay usuarios, no se hace nada.
        if (contexto.Usuarios.Any())
        {
            return;
        }

        var admin = new Usuario
        {
            Nombre = "Administrador EcoTransform",
            Correo = CorreoAdmin,
            Rol = RolUsuario.ADM,
            Activo = true
        };

        // La contraseña se guarda como hash, nunca en texto plano.
        admin.ContrasenaHash = new PasswordHasher<Usuario>()
            .HashPassword(admin, ContrasenaAdmin);

        contexto.Usuarios.Add(admin);
        contexto.SaveChanges();
    }
}