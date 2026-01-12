using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace GaltaAgenda.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string? Nombre { get; set; }

    [StringLength(100)]
    public string? Apellido { get; set; }

    public string NombreCompleto => $"{Nombre} {Apellido}".Trim();

    [StringLength(20)]
    public string? Telefono { get; set; }

    [StringLength(500)]
    public string? FotoUrl { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public bool EsAdmin { get; set; } = false;

    public virtual ICollection<Reserva> Reservas { get; set; } = new List<Reserva>();
}

public class Disponibilidad
{
    public int Id { get; set; }

    [Required]
    public DayOfWeek DiaSemana { get; set; }

    [Required]
    public TimeSpan HoraInicio { get; set; }

    [Required]
    public TimeSpan HoraFin { get; set; }

    public int DuracionMinutos { get; set; } = 60;
    public int IntervaloMinutos { get; set; } = 0;
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
}

public class BloqueoFecha
{
    public int Id { get; set; }

    [Required]
    public DateTime Fecha { get; set; }

    [StringLength(200)]
    public string? Motivo { get; set; }

    public bool DiaCompleto { get; set; } = true;
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
}

public class Reserva
{
    public int Id { get; set; }

    [Required]
    public string UsuarioId { get; set; } = string.Empty;

    [Required]
    public DateTime FechaHora { get; set; }

    public int DuracionMinutos { get; set; } = 60;

    public DateTime FechaHoraFin => FechaHora.AddMinutes(DuracionMinutos);

    [StringLength(500)]
    public string? Notas { get; set; }

    public EstadoReserva Estado { get; set; } = EstadoReserva.Pendiente;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaConfirmacion { get; set; }
    public DateTime? FechaCancelacion { get; set; }

    [StringLength(500)]
    public string? MotivoCancelacion { get; set; }

    [StringLength(200)]
    public string? GoogleCalendarEventId { get; set; }

    public string? NombreCliente => Usuario?.NombreCompleto;
    public string? EmailCliente => Usuario?.Email;
    public string? FotoCliente => Usuario?.FotoUrl;

    public virtual ApplicationUser? Usuario { get; set; }
}

public enum EstadoReserva
{
    Pendiente = 0,
    Confirmada = 1,
    Cancelada = 2,
    Completada = 3,
    NoAsistio = 4
}

public class DisponibilidadViewModel
{
    public List<Disponibilidad> Disponibilidades { get; set; } = new();
    public Disponibilidad Nueva { get; set; } = new();
    public int DuracionCitaMinutos { get; set; } = 60;
    public List<DiaDisponibilidad> Dias { get; set; } = new();
}

public class DiaDisponibilidad
{
    public DayOfWeek DiaSemana { get; set; }
    public string NombreDia { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
}

public class AdminDashboardViewModel
{
    public int ReservasHoy { get; set; }
    public int ReservasSemana { get; set; }
    public int ReservasMes { get; set; }
    public int TotalReservasHoy { get; set; }
    public int TotalReservasSemana { get; set; }
    public int TotalReservasMes { get; set; }
    public int ReservasPendientes { get; set; }
    public List<Reserva> ProximasReservas { get; set; } = new();
}

public class ReservaDetalleViewModel
{
    public int Id { get; set; }
    public Reserva Reserva { get; set; } = new();
    public ApplicationUser? Usuario { get; set; }
    public DateTime FechaHora { get; set; }
    public EstadoReserva Estado { get; set; }
    public string? Notas { get; set; }
    public int DuracionMinutos { get; set; } = 60;
}

public class ConfiguracionSistema
{
    public int Id { get; set; }

    [StringLength(100)]
    public string Clave { get; set; } = string.Empty;

    [StringLength(500)]
    public string Valor { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Descripcion { get; set; }
}