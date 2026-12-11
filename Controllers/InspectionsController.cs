using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;

namespace SafetyPlatform.Controllers;

[Authorize]
public class InspectionsController : Controller
{
    private readonly AppDbContext _db;
    public InspectionsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Inspections.Include(i => i.Department).OrderByDescending(i => i.InspectionDate).ToListAsync());

    [Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync();
        return View(new Inspection { InspectorName = User.Identity?.Name ?? "" });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Create(Inspection inspection)
    {
        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(inspection.DepartmentId);
            return View(inspection);
        }

        _db.Inspections.Add(inspection);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Inspection saved. Compliance score: {inspection.Score:0}%";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(int? selected = null) =>
        ViewBag.Departments = new SelectList(await _db.Departments.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", selected);
}
