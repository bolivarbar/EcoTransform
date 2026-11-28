namespace EcoTransform.Api.Entities;

/// <summary>
/// Roles del sistema EcoTransform. Cada usuario tiene exactamente un rol,
/// que determina a qué endpoints de la API puede acceder.
/// </summary>
public enum RolUsuario
{
    /// <summary>Administra usuarios, organizaciones, permisos y configuración general.</summary>
    ADM = 1,

    /// <summary>Encargado de recepción: proveedores, lotes, clasificación y movimientos.</summary>
    REC = 2,

    /// <summary>Analista de procesos: recetas, simulaciones y optimización.</summary>
    ING = 3,

    /// <summary>Gestor ambiental/calidad: revisa supuestos, criterios y resultados.</summary>
    GES = 4,

    /// <summary>Cliente/aliado: consulta fichas y resultados aprobados.</summary>
    CLI = 5
}