using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;
using SafetyPlatform.ViewModels;

namespace SafetyPlatform.Controllers;

[Authorize(Roles = Roles.Staff)]
public class WorkersController : Controller
{
    private readonly AppDbContext _db;
    public WorkersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.Workers.Include(w => w.Department).OrderBy(w => w.FullName).ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var worker = await _db.Workers.Include(w => w.Department).FirstOrDefaultAsync(w => w.Id == id);
        if (worker == null) return NotFound();

        var vm = new WorkerProfileViewModel
        {
            Worker = worker,
            Training = await _db.TrainingAttendances.Include(a => a.TrainingSession)
                .Where(a => a.WorkerId == id).OrderByDescending(a => a.TrainingSession!.ScheduledOn).ToListAsync(),
            PpeChecks = await _db.PpeChecks.Where(p => p.WorkerId == id).OrderByDescending(p => p.CheckDate).ToListAsync(),
            Incidents = await _db.Incidents.Where(i => i.WorkerId == id).OrderByDescending(i => i.IncidentDate).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync();
        return View(new Worker());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EmployeeCode,FullName,Designation,WorkLocation,DepartmentId,JoinDate,TrainingCertified,CertificationExpiry")] Worker worker)
    {
        if (await _db.Workers.AnyAsync(w => w.EmployeeCode == worker.EmployeeCode))
            ModelState.AddModelError(nameof(worker.EmployeeCode), "Employee code already exists.");

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(worker.DepartmentId);
            return View(worker);
        }

        _db.Workers.Add(worker);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Worker added.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var worker = await _db.Workers.FindAsync(id);
        if (worker == null) return NotFound();
        await LoadDepartmentsAsync(worker.DepartmentId);
        return View(worker);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,EmployeeCode,FullName,Designation,WorkLocation,DepartmentId,JoinDate,TrainingCertified,CertificationExpiry")] Worker worker)
    {
        if (id != worker.Id) return BadRequest();

        if (await _db.Workers.AnyAsync(w => w.EmployeeCode == worker.EmployeeCode && w.Id != id))
            ModelState.AddModelError(nameof(worker.EmployeeCode), "Employee code already exists.");

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(worker.DepartmentId);
            return View(worker);
        }

        _db.Update(worker);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Worker updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var worker = await _db.Workers.FindAsync(id);
        if (worker != null)
        {
            try
            {
                _db.Workers.Remove(worker);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Worker removed.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Cannot delete: this worker is assigned to corrective actions.";
            }
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(int? selected = null) =>
        ViewBag.Departments = new SelectList(await _db.Departments.OrderBy(d => d.Name).ToListAsync(), "Id", "Name", selected);
}
