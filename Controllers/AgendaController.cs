using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using GaltaAgenda.Models;
using GaltaAgenda.Services;

namespace GaltaAgenda.Controllers;

[Authorize]
public class AgendaController : Controller
{
    private readonly IAgendaService _agendaService;
    private readonly IEmailService _emailService;
    private readonly IGoogleCalendarService _googleCalendarService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AgendaController> _logger;

    public AgendaController(
        IAgendaService agendaService,
        IEmailService emailService,
        IGoogleCalendarService googleCalendarService,
        UserManager<ApplicationUser> userManager,
        ILogger<AgendaController> logger)
    {
        _agendaService = agendaService;
        _emailService = emailService;
        _googleCalendarService = googleCalendarService;
        _userManager = userManager;
        _logger = logger;
    }

    // GET: /Agenda - Calendario para agendar
    public IActionResult Index()
    {
        return View();
    }

    // GET: /Agenda/Horarios?fecha=2024-01-15
    [HttpGet]
    public async Task<IActionResult> Horarios(DateTime fecha)
    {
        var horarios = await _agendaService.GetHorariosDisponiblesAsync(fecha);
        return Json(horarios.Select(h => new 
        { 
            hora = h.ToString("HH:mm"),
            fechaHora = h.ToString("yyyy-MM-ddTHH:mm:ss")
        }));
    }

    // POST: /Agenda/Reservar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reservar([FromBody] ReservarRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { error = "Datos inválidos" });

        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        var reserva = await _agendaService.CrearReservaAsync(
            user.Id, 
            request.FechaHora, 
            request.Notas);

        if (reserva == null)
            return BadRequest(new { error = "El horario ya no está disponible" });

        // Enviar emails
        await _emailService.EnviarConfirmacionReservaAsync(reserva, user);
        await _emailService.EnviarNotificacionAdminAsync(reserva, user);

        // Agregar a Google Calendar si hay token
        var accessToken = HttpContext.Session.GetString("GoogleAccessToken");
        if (!string.IsNullOrEmpty(accessToken))
        {
            var eventId = await _googleCalendarService.CrearEventoAsync(accessToken, reserva, user);
            // Aquí podrías guardar eventId en la reserva si lo necesitas
        }

        return Ok(new { 
            success = true, 
            message = "Reserva creada exitosamente",
            reservaId = reserva.Id
        });
    }

    // GET: /Agenda/MisReservas
    public async Task<IActionResult> MisReservas()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return RedirectToAction("Login", "Account");

        var reservas = await _agendaService.GetReservasUsuarioAsync(user.Id);
        return View(reservas);
    }

    // POST: /Agenda/Cancelar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id, string motivo)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null)
            return Unauthorized();

        var result = await _agendaService.CancelarReservaAsync(id, motivo);
        
        if (result)
        {
            TempData["Success"] = "Reserva cancelada exitosamente.";
        }
        else
        {
            TempData["Error"] = "No se pudo cancelar la reserva.";
        }

        return RedirectToAction(nameof(MisReservas));
    }
}

public class ReservarRequest
{
    public DateTime FechaHora { get; set; }
    public string? Notas { get; set; }
}
