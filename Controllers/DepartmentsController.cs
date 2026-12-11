using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;

namespace SafetyPlatform.Controllers;

[Authorize(Roles = Roles.Staff)]
public class DepartmentsController : Controller
{
    private readonly AppDbContext _db;
    public DepartmentsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Departments.Include(d => d.Workers).OrderBy(d => d.Name).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Location")] Department department)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Department name is required.";
            return RedirectToAction(nameof(Index));
        }

        _db.Departments.Add(department);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Department added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var dept = await _db.Departments.FindAsync(id);
        if (dept == null) return RedirectToAction(nameof(Index));

        var inUse = await _db.Workers.AnyAsync(w => w.DepartmentId == id) ||
                    await _db.Incidents.AnyAsync(i => i.DepartmentId == id) ||
                    await _db.Inspections.AnyAsync(i => i.DepartmentId == id);
        if (inUse)
        {
            TempData["Error"] = "Cannot delete a department that has workers, incidents or inspections.";
            return RedirectToAction(nameof(Index));
        }

        _db.Departments.Remove(dept);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Department deleted.";
        return RedirectToAction(nameof(Index));
    }
}
