using System.Text.RegularExpressions;

namespace EcoTransform.Api.Services;

/// <summary>
/// Reglas de validación compartidas por usuarios y proveedores.
/// </summary>
public static class Validaciones
{
    /// <summary>Comprueba el formato usuario@dominio.extensión.</summary>
    public static bool EsCorreoValido(string? correo) =>
        correo is not null && correo.Length <= 150 && Regex.IsMatch(correo,
            @"^[A-Za-z0-9_%+-]+(\.[A-Za-z0-9_%+-]+)*@([A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,}$");

    /// <summary>Solo letras, separadas por un espacio, guion o apóstrofo.</summary>
    public static bool EsNombreValido(string? texto) =>
        texto is not null && texto.Length is >= 2 and <= 100
        && Regex.IsMatch(texto, @"^\p{L}+([ '\-]\p{L}+)*$");

    /// <summary>Cédula ecuatoriana: 10 dígitos, provincia y dígito verificador (módulo 10).</summary>
    public static bool EsCedulaValida(string? cedula)
    {
        if (cedula is null || cedula.Length != 10 || !cedula.All(char.IsAsciiDigit)
            || !EsProvinciaValida(cedula))
        {
            return false;
        }

        var suma = 0;

        // Las posiciones impares se multiplican por 2; si pasan de 9 se restan 9.
        for (var i = 0; i < 9; i++)
        {
            var valor = (cedula[i] - '0') * (i % 2 == 0 ? 2 : 1);
            suma += valor > 9 ? valor - 9 : valor;
        }

        var verificador = (10 - suma % 10) % 10;
        return verificador == cedula[9] - '0';
    }

    /// <summary>RUC ecuatoriano: 13 dígitos (persona natural, pública o privada).</summary>
    public static bool EsRucValido(string? ruc)
    {
        if (ruc is null || ruc.Length != 13 || !ruc.All(char.IsAsciiDigit)
            || !EsProvinciaValida(ruc))
        {
            return false;
        }

        // Persona natural: cédula válida más el número de establecimiento.
        if (EsCedulaValida(ruc[..10]))
        {
            return ruc[10..] != "000";
        }

        // Entidad pública (6) o sociedad privada (9): se valida la estructura.
        return ruc[2] switch
        {
            '6' => ruc[9..] != "0000",
            '9' => ruc[10..] != "000",
            _ => false
        };
    }

    /// <summary>
    /// Revisa los datos personales de un usuario.
    /// Devuelve el primer error encontrado, o null si todo es correcto.
    /// </summary>
    public static string? ValidarPersona(
        string? nombres, string? apellidos, string? tipo, string? numero,
        string? direccion, string? telefono, string? correo)
    {
        if (!EsNombreValido(nombres?.Trim()))
            return "Escriba nombres válidos (solo letras, mínimo 2).";

        if (!EsNombreValido(apellidos?.Trim()))
            return "Escriba apellidos válidos (solo letras, mínimo 2).";

        if (tipo != "CEDULA" && tipo != "RUC")
            return "Seleccione el tipo de identificación: cédula o RUC.";

        if (tipo == "CEDULA" && !EsCedulaValida(numero?.Trim()))
            return "El número de cédula no es válido.";

        if (tipo == "RUC" && !EsRucValido(numero?.Trim()))
            return "El número de RUC no es válido.";

        if (direccion is null || direccion.Trim().Length is < 5 or > 200)
            return "Escriba la dirección de domicilio (entre 5 y 200 caracteres).";

        // El teléfono es opcional; si se escribe: celular (09 + 8 dígitos) o fijo (02 a 07 + 7 dígitos).
        if (!string.IsNullOrWhiteSpace(telefono) && !Regex.IsMatch(telefono.Trim(), @"^(09[0-9]{8}|0[2-7][0-9]{7})$"))
            return "Escriba un celular (09 y 8 dígitos más) o un fijo (02 a 07 y 7 dígitos más).";

        if (!EsCorreoValido(correo?.Trim()))
            return "El correo no tiene un formato válido.";

        return null;
    }
    /// <summary>Los dos primeros dígitos son la provincia: 01 a 24, o 30 (exterior).</summary>
    private static bool EsProvinciaValida(string numero)
    {
        var provincia = int.Parse(numero[..2]);
        return (provincia >= 1 && provincia <= 24) || provincia == 30;
    }
}