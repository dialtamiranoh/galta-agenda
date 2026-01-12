using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using GaltaAgenda.Models;
using GaltaAgenda.Services;

namespace GaltaAgenda.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly IAgendaService _agendaService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IAgendaService agendaService,
        UserManager<ApplicationUser> userManager,
        ILogger<AdminController> logger)
    {
        _agendaService = agendaService;
        _userManager = userManager;
        _logger = logger;
    }

    // GET: /Admin - Dashboard
    public async Task<IActionResult> Index()
    {
        var hoy = DateTime.Today;
        var inicioSemana = hoy;
        var finSemana = hoy.AddDays(7);
        var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
        var finMes = inicioMes.AddMonths(1);

        var reservasHoy = await _agendaService.GetReservasPorFechaAsync(hoy);
        var reservasSemana = await _agendaService.GetTodasReservasAsync(hoy, finSemana);
        var reservasMes = await _agendaService.GetTodasReservasAsync(inicioMes, finMes);

        var model = new AdminDashboardViewModel
        {
            TotalReservasHoy = reservasHoy.Count,
            TotalReservasSemana = reservasSemana.Count,
            TotalReservasMes = reservasMes.Count,
            ReservasPendientes = reservasSemana.Count(r => r.Estado == EstadoReserva.Pendiente),
            ProximasReservas = reservasSemana
                .Where(r => r.Estado == EstadoReserva.Pendiente || r.Estado == EstadoReserva.Confirmada)
                .OrderBy(r => r.FechaHora)
                .Take(10)
                .ToList()
        };

        return View(model);
    }

    // GET: /Admin/Reservas
    public async Task<IActionResult> Reservas(DateTime? desde = null, DateTime? hasta = null)
    {
        desde ??= DateTime.Today.AddMonths(-1);
        hasta ??= DateTime.Today.AddMonths(1);

        var reservas = await _agendaService.GetTodasReservasAsync(desde, hasta);

        ViewBag.Desde = desde;
        ViewBag.Hasta = hasta;

        return View(reservas);
    }

    // GET: /Admin/Calendario
    public async Task<IActionResult> Calendario()
    {
        return View();
    }

    // GET: /Admin/ReservasPorFecha (API para calendario)
    [HttpGet]
    public async Task<IActionResult> ReservasPorFecha(DateTime start, DateTime end)
    {
        var reservas = await _agendaService.GetTodasReservasAsync(start, end);

        var eventos = reservas.Select(r => new
        {
            id = r.Id,
            title = r.Usuario?.NombreCompleto ?? "Sin nombre",
            start = r.FechaHora.ToString("yyyy-MM-ddTHH:mm:ss"),
            end = r.FechaHoraFin.ToString("yyyy-MM-ddTHH:mm:ss"),
            color = GetColorPorEstado(r.Estado),
            extendedProps = new
            {
                estado = r.Estado.ToString(),
                email = r.Usuario?.Email,
                telefono = r.Usuario?.Telefono,
                notas = r.Notas
            }
        });

        return Json(eventos);
    }

    private string GetColorPorEstado(EstadoReserva estado) => estado switch
    {
        EstadoReserva.Pendiente => "#ffc107",
        EstadoReserva.Confirmada => "#28a745",
        EstadoReserva.Cancelada => "#dc3545",
        EstadoReserva.Completada => "#6c757d",
        EstadoReserva.NoAsistio => "#fd7e14",
        _ => "#007bff"
    };

    // POST: /Admin/CambiarEstado
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, EstadoReserva estado)
    {
        var result = await _agendaService.ActualizarEstadoAsync(id, estado);

        if (result)
            TempData["Success"] = "Estado actualizado correctamente.";
        else
            TempData["Error"] = "No se pudo actualizar el estado.";

        return RedirectToAction(nameof(Reservas));
    }

    // GET: /Admin/Disponibilidad
    public async Task<IActionResult> Disponibilidad()
    {
        var disponibilidades = await _agendaService.GetDisponibilidadesAsync();

        var diasSemana = new[] { "Domingo", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado" };

        var model = new DisponibilidadViewModel
        {
            Disponibilidades = disponibilidades.ToList(),
            DuracionCitaMinutos = disponibilidades.FirstOrDefault()?.DuracionMinutos ?? 60,
            Dias = Enumerable.Range(0, 7).Select(i =>
            {
                var disp = disponibilidades.FirstOrDefault(d => (int)d.DiaSemana == i);
                return new DiaDisponibilidad
                {
                    DiaSemana = (DayOfWeek)i,
                    NombreDia = diasSemana[i],
                    Activo = disp?.Activo ?? false,
                    HoraInicio = disp?.HoraInicio ?? new TimeSpan(9, 0, 0),
                    HoraFin = disp?.HoraFin ?? new TimeSpan(18, 0, 0)
                };
            }).ToList()
        };

        return View(model);
    }

    // POST: /Admin/GuardarDisponibilidad
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarDisponibilidad(DisponibilidadViewModel modelo)
    {
        if (modelo.Dias == null)
        {
            TempData["Error"] = "Datos inválidos.";
            return RedirectToAction(nameof(Disponibilidad));
        }

        foreach (var dia in modelo.Dias)
        {
            var disponibilidad = new Disponibilidad
            {
                DiaSemana = dia.DiaSemana,
                HoraInicio = dia.HoraInicio,
                HoraFin = dia.HoraFin,
                DuracionMinutos = modelo.DuracionCitaMinutos,
                Activo = dia.Activo
            };
            await _agendaService.GuardarDisponibilidadAsync(disponibilidad);
        }

        TempData["Success"] = "Disponibilidad guardada correctamente.";
        return RedirectToAction(nameof(Disponibilidad));
    }

    // POST: /Admin/EliminarDisponibilidad
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarDisponibilidad(int id)
    {
        var result = await _agendaService.EliminarDisponibilidadAsync(id);

        if (result)
            TempData["Success"] = "Disponibilidad eliminada.";
        else
            TempData["Error"] = "No se pudo eliminar.";

        return RedirectToAction(nameof(Disponibilidad));
    }

    // GET: /Admin/Bloqueos
    public async Task<IActionResult> Bloqueos()
    {
        var bloqueos = await _agendaService.GetBloqueosAsync();
        return View(bloqueos);
    }

    // POST: /Admin/BloquearFecha
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BloquearFecha(DateTime fecha, string? motivo)
    {
        await _agendaService.BloquearFechaAsync(fecha, motivo);
        TempData["Success"] = $"Fecha {fecha:dd/MM/yyyy} bloqueada.";

        return RedirectToAction(nameof(Bloqueos));
    }

    // POST: /Admin/EliminarBloqueo
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarBloqueo(int id)
    {
        var result = await _agendaService.EliminarBloqueoAsync(id);

        if (result)
            TempData["Success"] = "Bloqueo eliminado.";
        else
            TempData["Error"] = "No se pudo eliminar el bloqueo.";

        return RedirectToAction(nameof(Bloqueos));
    }
}