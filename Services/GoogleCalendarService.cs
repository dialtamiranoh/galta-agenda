using Google.Apis.Auth.OAuth2;
using Google.Apis.Calendar.v3;
using Google.Apis.Calendar.v3.Data;
using Google.Apis.Services;
using GaltaAgenda.Models;

namespace GaltaAgenda.Services;

public interface IGoogleCalendarService
{
    Task<string?> CrearEventoAsync(string accessToken, Reserva reserva, ApplicationUser usuario);
    Task<bool> EliminarEventoAsync(string accessToken, string eventId);
}

public class GoogleCalendarService : IGoogleCalendarService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleCalendarService> _logger;

    public GoogleCalendarService(IConfiguration configuration, ILogger<GoogleCalendarService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<string?> CrearEventoAsync(string accessToken, Reserva reserva, ApplicationUser usuario)
    {
        try
        {
            var credential = GoogleCredential.FromAccessToken(accessToken);
            
            var service = new CalendarService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "GALTA Agenda"
            });

            var evento = new Event
            {
                Summary = "Cita - GALTA",
                Description = $"Cita agendada en GALTA Agenda.\n{reserva.Notas ?? ""}",
                Start = new EventDateTime
                {
                    DateTime = reserva.FechaHora,
                    TimeZone = "America/Santiago"
                },
                End = new EventDateTime
                {
                    DateTime = reserva.FechaHoraFin,
                    TimeZone = "America/Santiago"
                },
                Reminders = new Event.RemindersData
                {
                    UseDefault = false,
                    Overrides = new List<EventReminder>
                    {
                        new EventReminder { Method = "email", Minutes = 24 * 60 }, // 1 día antes
                        new EventReminder { Method = "popup", Minutes = 60 }       // 1 hora antes
                    }
                }
            };

            var request = service.Events.Insert(evento, "primary");
            var createdEvent = await request.ExecuteAsync();

            _logger.LogInformation("Evento de Google Calendar creado: {EventId}", createdEvent.Id);
            return createdEvent.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear evento en Google Calendar");
            return null;
        }
    }

    public async Task<bool> EliminarEventoAsync(string accessToken, string eventId)
    {
        try
        {
            var credential = GoogleCredential.FromAccessToken(accessToken);
            
            var service = new CalendarService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "GALTA Agenda"
            });

            await service.Events.Delete("primary", eventId).ExecuteAsync();
            _logger.LogInformation("Evento de Google Calendar eliminado: {EventId}", eventId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar evento de Google Calendar: {EventId}", eventId);
            return false;
        }
    }
}
