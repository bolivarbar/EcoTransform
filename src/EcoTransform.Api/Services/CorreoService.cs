using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EcoTransform.Api.Services;

/// <summary>
/// Envía correos desde la cuenta de Gmail configurada en los secretos de usuario.
/// </summary>
public class CorreoService
{
    private const string Servidor = "smtp.gmail.com";
    private const int Puerto = 587;

    private readonly IConfiguration _configuracion;

    /// <summary>Recibe la configuración, de donde se leen el correo y su clave.</summary>
    public CorreoService(IConfiguration configuracion)
    {
        _configuracion = configuracion;
    }

    /// <summary>Envía al usuario el código para recuperar su contraseña.</summary>
    /// <param name="destinatario">Correo de la cuenta.</param>
    /// <param name="nombre">Nombre del usuario.</param>
    /// <param name="codigo">Código de 6 dígitos.</param>
    /// <param name="minutos">Minutos de validez del código.</param>
    public async Task EnviarCodigoRecuperacionAsync(
        string destinatario, string nombre, string codigo, int minutos)
    {
        var remitente = _configuracion["Correo:Usuario"];
        var clave = _configuracion["Correo:Clave"];

        if (string.IsNullOrWhiteSpace(remitente) || string.IsNullOrWhiteSpace(clave))
        {
            throw new InvalidOperationException("Falta configurar Correo:Usuario y Correo:Clave.");
        }

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress("EcoTransform", remitente));
        mensaje.To.Add(new MailboxAddress(nombre, destinatario));
        mensaje.Subject = "Código de recuperación de contraseña";
        mensaje.Body = new TextPart("plain")
        {
            Text = $"Hola {nombre}:\n\n" +
                   $"Su código de recuperación es: {codigo}\n" +
                   $"Vence en {minutos} minutos.\n\n" +
                   "Si usted no lo solicitó, ignore este correo."
        };

        using var cliente = new SmtpClient();
        await cliente.ConnectAsync(Servidor, Puerto, SecureSocketOptions.StartTls);

        // Gmail muestra la contraseña de aplicación con espacios; se quitan.
        await cliente.AuthenticateAsync(remitente, clave.Replace(" ", ""));
        await cliente.SendAsync(mensaje);
        await cliente.DisconnectAsync(true);
    }
}