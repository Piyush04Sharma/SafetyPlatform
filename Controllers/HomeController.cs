using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IIncidentService _service;
    public HomeController(IIncidentService service) => _service = service;

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Safety Dashboard";
        var vm = await _service.GetDashboardAsync();
        return View(vm);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
