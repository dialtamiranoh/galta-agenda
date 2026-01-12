using Microsoft.AspNetCore.Mvc;

namespace GaltaAgenda.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Agenda");
        }
        return View();
    }

    public IActionResult Error()
    {
        return View();
    }
}
