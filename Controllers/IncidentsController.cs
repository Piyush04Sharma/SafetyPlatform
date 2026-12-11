using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers;

[Authorize]
public class IncidentsController : Controller
{
    private readonly IIncidentService _service;
    private readonly AppDbContext _db;
    private readonly IEvidenceService _evidence;

    public IncidentsController(IIncidentService service, AppDbContext db, IEvidenceService evidence)
    {
        _service = service;
        _db = db;
        _evidence = evidence;
    }

    // GET /Incidents?search=fire&severity=Critical&status=Closed   (QueryString filters)
    public async Task<IActionResult> Index(string? search, IncidentSeverity? severity, IncidentStatus? status)
    {
        ViewBag.Search = search;
        ViewBag.Severity = severity;
        ViewBag.Status = status;
        ViewData["LastViewed"] = HttpContext.Session.GetString("LastViewedIncident");   // Session
        return View(await _service.GetFilteredAsync(search, severity, status));
    }

    public async Task<IActionResult> Details(int id)
    {
        var incident = await _service.GetAsync(id);
        if (incident == null) return NotFound();

        HttpContext.Session.SetString("LastViewedIncident", incident.Title);
        return View(incident);
    }

    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new Incident { IncidentDate = DateTime.Now });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Description,IncidentDate,Location,Severity,DepartmentId,WorkerId")] Incident incident, List<IFormFile>? evidence)
    {
        if (incident.IncidentDate > DateTime.Now.AddMinutes(5))
            ModelState.AddModelError(nameof(incident.IncidentDate), "Incident date cannot be in the future.");

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(incident.DepartmentId, incident.WorkerId);
            return View(incident);
        }

        incident.Status = IncidentStatus.Reported;
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
            incident.ReportedByUserId = uid;

        await _service.CreateAsync(incident);

        var (saved, errors) = await _evidence.SaveAsync(evidence, incident.Id, null, User.Identity?.Name ?? "unknown");
        TempData["Success"] = $"Incident reported successfully. {saved} evidence file(s) uploaded.";
        if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Edit(int id)
    {
        var incident = await _service.GetAsync(id);
        if (incident == null) return NotFound();
        await LoadListsAsync(incident.DepartmentId, incident.WorkerId);
        return View(incident);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,IncidentDate,Location,Severity,Status,DepartmentId,WorkerId")] Incident incident)
    {
        if (id != incident.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(incident.DepartmentId, incident.WorkerId);
            return View(incident);
        }

        if (!await _service.UpdateAsync(incident)) return NotFound();
        TempData["Success"] = "Incident updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id);
        TempData["Success"] = "Incident deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync(int? deptId = null, int? workerId = null)
    {
        ViewBag.Departments = new SelectList(await _db.Departments.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", deptId);
        ViewBag.Workers = new SelectList(await _db.Workers.OrderBy(w => w.FullName).ToListAsync(), "Id", "FullName", workerId);
    }
}
