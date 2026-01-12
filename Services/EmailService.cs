using System.Net;
using System.Net.Mail;
using GaltaAgenda.Models;

namespace GaltaAgenda.Services;

public interface IEmailService
{
    Task<bool> EnviarConfirmacionReservaAsync(Reserva reserva, ApplicationUser usuario);
    Task<bool> EnviarNotificacionAdminAsync(Reserva reserva, ApplicationUser usuario);
    Task<bool> EnviarCancelacionAsync(Reserva reserva, ApplicationUser usuario);
    Task<bool> EnviarRecordatorioAsync(Reserva reserva, ApplicationUser usuario);
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> EnviarConfirmacionReservaAsync(Reserva reserva, ApplicationUser usuario)
    {
        var subject = "Confirmación de tu cita - GALTA Agenda";
        var body = GenerarEmailConfirmacion(reserva, usuario);
        
        return await EnviarEmailAsync(usuario.Email!, subject, body);
    }

    public async Task<bool> EnviarNotificacionAdminAsync(Reserva reserva, ApplicationUser usuario)
    {
        var adminEmail = _configuration["EmailSettings:AdminEmail"];
        var subject = $"Nueva cita agendada - {usuario.NombreCompleto}";
        var body = GenerarEmailAdmin(reserva, usuario);
        
        return await EnviarEmailAsync(adminEmail!, subject, body);
    }

    public async Task<bool> EnviarCancelacionAsync(Reserva reserva, ApplicationUser usuario)
    {
        var subject = "Cita cancelada - GALTA Agenda";
        var body = GenerarEmailCancelacion(reserva, usuario);
        
        return await EnviarEmailAsync(usuario.Email!, subject, body);
    }

    public async Task<bool> EnviarRecordatorioAsync(Reserva reserva, ApplicationUser usuario)
    {
        var subject = "Recordatorio de tu cita mañana - GALTA Agenda";
        var body = GenerarEmailRecordatorio(reserva, usuario);
        
        return await EnviarEmailAsync(usuario.Email!, subject, body);
    }

    private async Task<bool> EnviarEmailAsync(string destinatario, string asunto, string cuerpo)
    {
        try
        {
            var smtpServer = _configuration["EmailSettings:SmtpServer"];
            var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "25");
            var fromEmail = _configuration["EmailSettings:FromEmail"];
            var fromName = _configuration["EmailSettings:FromName"];

            using var client = new SmtpClient(smtpServer, smtpPort);
            
            var smtpUser = _configuration["EmailSettings:SmtpUser"];
            if (!string.IsNullOrEmpty(smtpUser))
            {
                client.Credentials = new NetworkCredential(
                    smtpUser,
                    _configuration["EmailSettings:SmtpPassword"]);
                client.EnableSsl = true;
            }

            var message = new MailMessage
            {
                From = new MailAddress(fromEmail!, fromName),
                Subject = asunto,
                Body = cuerpo,
                IsBodyHtml = true
            };
            message.To.Add(destinatario);

            await client.SendMailAsync(message);
            _logger.LogInformation("Email enviado a {Destinatario}: {Asunto}", destinatario, asunto);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar email a {Destinatario}", destinatario);
            return false;
        }
    }

    private string GenerarEmailConfirmacion(Reserva reserva, ApplicationUser usuario)
    {
        var siteUrl = _configuration["SiteSettings:Url"];
        var googleCalendarUrl = GenerarGoogleCalendarUrl(reserva);
        
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: 'Segoe UI', Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #0a0a0a 0%, #1a1a1a 100%); color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .header h1 {{ margin: 0; font-size: 28px; }}
        .content {{ background: #f9f9f9; padding: 30px; border-radius: 0 0 10px 10px; }}
        .info-box {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; border-left: 4px solid #ff4d4d; }}
        .info-item {{ margin: 10px 0; }}
        .info-label {{ font-weight: bold; color: #666; }}
        .btn {{ display: inline-block; padding: 12px 30px; background: #ff4d4d; color: white; text-decoration: none; border-radius: 25px; margin: 10px 5px; }}
        .btn-secondary {{ background: #4285f4; }}
        .footer {{ text-align: center; padding: 20px; color: #666; font-size: 12px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>✓ Cita Confirmada</h1>
        </div>
        <div class='content'>
            <p>Hola <strong>{usuario.Nombre}</strong>,</p>
            <p>Tu cita ha sido agendada exitosamente. Aquí están los detalles:</p>
            
            <div class='info-box'>
                <div class='info-item'>
                    <span class='info-label'>📅 Fecha:</span> {reserva.FechaHora:dddd, dd MMMM yyyy}
                </div>
                <div class='info-item'>
                    <span class='info-label'>🕐 Hora:</span> {reserva.FechaHora:HH:mm} hrs
                </div>
                <div class='info-item'>
                    <span class='info-label'>⏱️ Duración:</span> {reserva.DuracionMinutos} minutos
                </div>
            </div>
            
            <p style='text-align: center;'>
                <a href='{googleCalendarUrl}' class='btn btn-secondary' target='_blank'>
                    📅 Agregar a Google Calendar
                </a>
                <a href='{siteUrl}/Agenda/MisReservas' class='btn'>
                    Ver mis citas
                </a>
            </p>
            
            <p style='color: #666; font-size: 14px;'>
                Si necesitas cancelar o reprogramar tu cita, puedes hacerlo desde tu panel de reservas 
                con al menos 24 horas de anticipación.
            </p>
        </div>
        <div class='footer'>
            <p>GALTA Agenda - Sistema de Reservas</p>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerarEmailAdmin(Reserva reserva, ApplicationUser usuario)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: #0a0a0a; color: white; padding: 20px; }}
        .content {{ background: #f5f5f5; padding: 20px; }}
        .info-box {{ background: white; padding: 15px; border-radius: 5px; margin: 15px 0; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>📅 Nueva Cita Agendada</h2>
        </div>
        <div class='content'>
            <div class='info-box'>
                <p><strong>Cliente:</strong> {usuario.NombreCompleto}</p>
                <p><strong>Email:</strong> {usuario.Email}</p>
                <p><strong>Teléfono:</strong> {usuario.Telefono ?? "No proporcionado"}</p>
                <hr>
                <p><strong>Fecha:</strong> {reserva.FechaHora:dddd, dd/MM/yyyy}</p>
                <p><strong>Hora:</strong> {reserva.FechaHora:HH:mm} hrs</p>
                <p><strong>Notas:</strong> {reserva.Notas ?? "Sin notas"}</p>
            </div>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerarEmailCancelacion(Reserva reserva, ApplicationUser usuario)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: #dc3545; color: white; padding: 20px; text-align: center; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>Cita Cancelada</h2>
        </div>
        <div style='padding: 20px;'>
            <p>Hola {usuario.Nombre},</p>
            <p>Tu cita del <strong>{reserva.FechaHora:dddd, dd/MM/yyyy a las HH:mm}</strong> hrs ha sido cancelada.</p>
            <p>Si deseas agendar una nueva cita, puedes hacerlo desde nuestra plataforma.</p>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerarEmailRecordatorio(Reserva reserva, ApplicationUser usuario)
    {
        return $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: #ffc107; color: #333; padding: 20px; text-align: center; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h2>⏰ Recordatorio de Cita</h2>
        </div>
        <div style='padding: 20px;'>
            <p>Hola {usuario.Nombre},</p>
            <p>Te recordamos que tienes una cita programada para <strong>mañana</strong>:</p>
            <p style='font-size: 18px; background: #f5f5f5; padding: 15px; border-radius: 5px;'>
                📅 {reserva.FechaHora:dddd, dd/MM/yyyy}<br>
                🕐 {reserva.FechaHora:HH:mm} hrs
            </p>
            <p>¡Te esperamos!</p>
        </div>
    </div>
</body>
</html>";
    }

    private string GenerarGoogleCalendarUrl(Reserva reserva)
    {
        var titulo = Uri.EscapeDataString("Cita - GALTA");
        var fechaInicio = reserva.FechaHora.ToString("yyyyMMddTHHmmss");
        var fechaFin = reserva.FechaHoraFin.ToString("yyyyMMddTHHmmss");
        var detalles = Uri.EscapeDataString($"Cita agendada en GALTA Agenda. {reserva.Notas ?? ""}");
        
        return $"https://calendar.google.com/calendar/render?action=TEMPLATE&text={titulo}&dates={fechaInicio}/{fechaFin}&details={detalles}";
    }
}
