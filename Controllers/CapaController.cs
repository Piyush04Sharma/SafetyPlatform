using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;

namespace SafetyPlatform.Controllers;

/// <summary>Corrective and Preventive Actions (CAPA).</summary>
[Authorize(Roles = Roles.Staff)]
public class CapaController : Controller
{
    private readonly AppDbContext _db;
    public CapaController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(CapaStatus? status)
    {
        ViewBag.Status = status;
        var q = _db.CapaActions.Include(c => c.AssignedTo)
            .Include(c => c.Investigation).ThenInclude(i => i!.Incident).AsQueryable();
        if (status.HasValue) q = q.Where(c => c.Status == status.Value);
        return View(await q.OrderBy(c => c.Status == CapaStatus.Verified).ThenBy(c => c.DueDate).ToListAsync());
    }

    public async Task<IActionResult> Create(int investigationId)
    {
        var inv = await _db.Investigations.Include(i => i.Incident).FirstOrDefaultAsync(i => i.Id == investigationId);
        if (inv == null) return NotFound();

        await LoadAsync();
        ViewBag.IncidentTitle = inv.Incident?.Title;
        return View(new CapaAction { InvestigationId = investigationId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("InvestigationId,Description,AssignedToWorkerId,DueDate")] CapaAction capa)
    {
        var inv = await _db.Investigations.Include(i => i.Incident).FirstOrDefaultAsync(i => i.Id == capa.InvestigationId);
        if (inv == null) return NotFound();

        if (capa.DueDate.Date < DateTime.Today)
            ModelState.AddModelError(nameof(capa.DueDate), "Deadline cannot be in the past.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(capa.AssignedToWorkerId);
            ViewBag.IncidentTitle = inv.Incident?.Title;
            return View(capa);
        }

        capa.Status = CapaStatus.Pending;
        _db.CapaActions.Add(capa);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Corrective action created.";
        return RedirectToAction("Details", "Investigations", new { id = capa.InvestigationId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var capa = await _db.CapaActions.Include(c => c.Investigation).ThenInclude(i => i!.Incident).FirstOrDefaultAsync(c => c.Id == id);
        if (capa == null) return NotFound();
        await LoadAsync(capa.AssignedToWorkerId);
        ViewBag.IncidentTitle = capa.Investigation?.Incident?.Title;
        return View(capa);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Description,AssignedToWorkerId,DueDate,Status,CompletionNotes,IssueResolved")] CapaAction model)
    {
        var capa = await _db.CapaActions.FindAsync(id);
        if (capa == null || id != model.Id) return NotFound();

        if (model.Status == CapaStatus.Verified && string.IsNullOrWhiteSpace(model.CompletionNotes))
            ModelState.AddModelError(nameof(model.CompletionNotes), "Add completion notes before verifying the action.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(model.AssignedToWorkerId);
            model.InvestigationId = capa.InvestigationId;
            return View(model);
        }

        capa.Description = model.Description;
        capa.AssignedToWorkerId = model.AssignedToWorkerId;
        capa.DueDate = model.DueDate;
        capa.CompletionNotes = model.CompletionNotes;
        capa.IssueResolved = model.IssueResolved;

        if (model.Status == CapaStatus.Verified && capa.Status != CapaStatus.Verified)
        {
            capa.VerifiedBy = User.Identity?.Name;
            capa.VerifiedOn = DateTime.Now;
        }
        else if (model.Status != CapaStatus.Verified)
        {
            capa.VerifiedBy = null;
            capa.VerifiedOn = null;
        }
        capa.Status = model.Status;

        await _db.SaveChangesAsync();
        TempData["Success"] = "Corrective action updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadAsync(int? selected = null) =>
        ViewBag.Workers = new SelectList(await _db.Workers.OrderBy(w => w.FullName).ToListAsync(), "Id", "FullName", selected);
}
