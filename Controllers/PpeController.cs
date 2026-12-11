using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers;

/// <summary>PPE verification (helmet, gloves, shoes, jacket) and violation tracking.</summary>
[Authorize]
public class PpeController : Controller
{
    private readonly AppDbContext _db;
    private readonly ReportService _reports;

    public PpeController(AppDbContext db, ReportService reports)
    {
        _db = db;
        _reports = reports;
    }

    public async Task<IActionResult> Index(string? result)
    {
        ViewBag.Result = result;
        var list = await _db.PpeChecks.Include(p => p.Worker).ThenInclude(w => w!.Department)
            .OrderByDescending(p => p.CheckDate).ThenByDescending(p => p.Id).ToListAsync();
        if (result == "Pass") list = list.Where(p => p.IsPass).ToList();
        if (result == "Fail") list = list.Where(p => !p.IsPass).ToList();
        return View(list);
    }

    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Create()
    {
        await LoadAsync();
        return View(new PpeCheck { InspectorName = User.Identity?.Name ?? "" });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Create(PpeCheck check)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(check.WorkerId);
            return View(check);
        }

        _db.PpeChecks.Add(check);
        await _db.SaveChangesAsync();
        TempData[check.IsPass ? "Success" : "Error"] = check.IsPass
            ? "PPE check saved: PASS."
            : $"PPE check saved: FAIL. Missing: {check.MissingItems}";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Violations() => View((await _reports.BuildAsync(12)).Violations);

    private async Task LoadAsync(int? selected = null) =>
        ViewBag.Workers = new SelectList(
            (await _db.Workers.OrderBy(w => w.FullName).ToListAsync())
                .Select(w => new { w.Id, Name = $"{w.EmployeeCode} - {w.FullName}" }), "Id", "Name", selected);
}
