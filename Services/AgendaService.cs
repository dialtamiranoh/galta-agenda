using Microsoft.EntityFrameworkCore;
using GaltaAgenda.Data;
using GaltaAgenda.Models;

namespace GaltaAgenda.Services;

public interface IAgendaService
{
    Task<List<DateTime>> GetHorariosDisponiblesAsync(DateTime fecha);
    Task<List<Disponibilidad>> GetDisponibilidadesAsync();
    Task<Reserva?> CrearReservaAsync(string usuarioId, DateTime fechaHora, string? notas = null);
    Task<List<Reserva>> GetReservasUsuarioAsync(string usuarioId);
    Task<List<Reserva>> GetReservasPorFechaAsync(DateTime fecha);
    Task<List<Reserva>> GetTodasReservasAsync(DateTime? desde = null, DateTime? hasta = null);
    Task<bool> CancelarReservaAsync(int reservaId, string motivo);
    Task<bool> ConfirmarReservaAsync(int reservaId);
    Task<bool> ActualizarEstadoAsync(int reservaId, EstadoReserva estado);
    Task<Disponibilidad?> GuardarDisponibilidadAsync(Disponibilidad disponibilidad);
    Task<bool> EliminarDisponibilidadAsync(int id);
    Task<bool> BloquearFechaAsync(DateTime fecha, string? motivo, bool diaCompleto = true);
    Task<List<BloqueoFecha>> GetBloqueosAsync();  
    Task<bool> EliminarBloqueoAsync(int id);   
}

public class AgendaService : IAgendaService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AgendaService> _logger;

    public AgendaService(ApplicationDbContext context, ILogger<AgendaService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<DateTime>> GetHorariosDisponiblesAsync(DateTime fecha)
    {
        var horarios = new List<DateTime>();
        var diaSemana = fecha.DayOfWeek;

        // Obtener disponibilidad para el día
        var disponibilidad = await _context.Disponibilidades
            .FirstOrDefaultAsync(d => d.DiaSemana == diaSemana && d.Activo);

        if (disponibilidad == null)
            return horarios;

        // Verificar si el día está bloqueado
        var bloqueo = await _context.BloqueosFecha
            .FirstOrDefaultAsync(b => b.Fecha.Date == fecha.Date && b.DiaCompleto);

        if (bloqueo != null)
            return horarios;

        // Obtener reservas existentes para el día
        var reservasDelDia = await _context.Reservas
            .Where(r => r.FechaHora.Date == fecha.Date && 
                       r.Estado != EstadoReserva.Cancelada)
            .Select(r => r.FechaHora)
            .ToListAsync();

        // Generar slots disponibles
        var horaActual = disponibilidad.HoraInicio;
        while (horaActual.Add(TimeSpan.FromMinutes(disponibilidad.DuracionMinutos)) <= disponibilidad.HoraFin)
        {
            var fechaHora = fecha.Date.Add(horaActual);
            
            // Verificar que no esté reservado
            if (!reservasDelDia.Any(r => r == fechaHora))
            {
                // Verificar que no sea en el pasado
                if (fechaHora > DateTime.Now.AddHours(1)) // Al menos 1 hora de anticipación
                {
                    horarios.Add(fechaHora);
                }
            }

            horaActual = horaActual.Add(TimeSpan.FromMinutes(disponibilidad.DuracionMinutos + disponibilidad.IntervaloMinutos));
        }

        return horarios;
    }

    public async Task<List<Disponibilidad>> GetDisponibilidadesAsync()
    {
        return await _context.Disponibilidades
            .OrderBy(d => d.DiaSemana)
            .ThenBy(d => d.HoraInicio)
            .ToListAsync();
    }

    public async Task<Reserva?> CrearReservaAsync(string usuarioId, DateTime fechaHora, string? notas = null)
    {
        // Verificar disponibilidad
        var horariosDisponibles = await GetHorariosDisponiblesAsync(fechaHora.Date);
        if (!horariosDisponibles.Contains(fechaHora))
        {
            _logger.LogWarning("Intento de reserva en horario no disponible: {FechaHora}", fechaHora);
            return null;
        }

        var reserva = new Reserva
        {
            UsuarioId = usuarioId,
            FechaHora = fechaHora,
            Notas = notas,
            Estado = EstadoReserva.Pendiente,
            FechaCreacion = DateTime.UtcNow
        };

        _context.Reservas.Add(reserva);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Reserva creada: {ReservaId} para usuario {UsuarioId}", reserva.Id, usuarioId);
        return reserva;
    }

    public async Task<List<Reserva>> GetReservasUsuarioAsync(string usuarioId)
    {
        return await _context.Reservas
            .Include(r => r.Usuario)
            .Where(r => r.UsuarioId == usuarioId)
            .OrderByDescending(r => r.FechaHora)
            .ToListAsync();
    }

    public async Task<List<Reserva>> GetReservasPorFechaAsync(DateTime fecha)
    {
        return await _context.Reservas
            .Include(r => r.Usuario)
            .Where(r => r.FechaHora.Date == fecha.Date)
            .OrderBy(r => r.FechaHora)
            .ToListAsync();
    }

    public async Task<List<Reserva>> GetTodasReservasAsync(DateTime? desde = null, DateTime? hasta = null)
    {
        var query = _context.Reservas
            .Include(r => r.Usuario)
            .AsQueryable();

        if (desde.HasValue)
            query = query.Where(r => r.FechaHora >= desde.Value);

        if (hasta.HasValue)
            query = query.Where(r => r.FechaHora <= hasta.Value);

        return await query
            .OrderByDescending(r => r.FechaHora)
            .ToListAsync();
    }

    public async Task<bool> CancelarReservaAsync(int reservaId, string motivo)
    {
        var reserva = await _context.Reservas.FindAsync(reservaId);
        if (reserva == null)
            return false;

        reserva.Estado = EstadoReserva.Cancelada;
        reserva.FechaCancelacion = DateTime.UtcNow;
        reserva.MotivoCancelacion = motivo;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ConfirmarReservaAsync(int reservaId)
    {
        var reserva = await _context.Reservas.FindAsync(reservaId);
        if (reserva == null)
            return false;

        reserva.Estado = EstadoReserva.Confirmada;
        reserva.FechaConfirmacion = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ActualizarEstadoAsync(int reservaId, EstadoReserva estado)
    {
        var reserva = await _context.Reservas.FindAsync(reservaId);
        if (reserva == null)
            return false;

        reserva.Estado = estado;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<Disponibilidad?> GuardarDisponibilidadAsync(Disponibilidad disponibilidad)
    {
        if (disponibilidad.Id == 0)
        {
            _context.Disponibilidades.Add(disponibilidad);
        }
        else
        {
            _context.Disponibilidades.Update(disponibilidad);
        }

        await _context.SaveChangesAsync();
        return disponibilidad;
    }

    public async Task<bool> EliminarDisponibilidadAsync(int id)
    {
        var disponibilidad = await _context.Disponibilidades.FindAsync(id);
        if (disponibilidad == null)
            return false;

        _context.Disponibilidades.Remove(disponibilidad);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> BloquearFechaAsync(DateTime fecha, string? motivo, bool diaCompleto = true)
    {
        var bloqueo = new BloqueoFecha
        {
            Fecha = fecha.Date,
            Motivo = motivo,
            DiaCompleto = diaCompleto
        };

        _context.BloqueosFecha.Add(bloqueo);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<BloqueoFecha>> GetBloqueosAsync()
    {
        return await _context.BloqueosFecha
            .OrderByDescending(b => b.Fecha)
            .ToListAsync();
    }

    public async Task<bool> EliminarBloqueoAsync(int id)
    {
        var bloqueo = await _context.BloqueosFecha.FindAsync(id);
        if (bloqueo == null)
            return false;

        _context.BloqueosFecha.Remove(bloqueo);
        await _context.SaveChangesAsync();
        return true;
    }
}
