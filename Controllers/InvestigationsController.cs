using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers;

[Authorize(Roles = Roles.Staff)]
public class InvestigationsController : Controller
{
    private readonly AppDbContext _db;
    private readonly PdfReportService _pdf;

    public InvestigationsController(AppDbContext db, PdfReportService pdf)
    {
        _db = db;
        _pdf = pdf;
    }

    public async Task<IActionResult> Index()
    {
        var list = await _db.Investigations.Include(i => i.Incident).ThenInclude(i => i!.Department)
            .OrderBy(i => i.Status == InvestigationStatus.Completed).ThenBy(i => i.DueDate).ToListAsync();
        return View(list);
    }

    private IQueryable<Investigation> FullQuery() => _db.Investigations
        .Include(i => i.Incident).ThenInclude(i => i!.Department)
        .Include(i => i.Incident).ThenInclude(i => i!.Worker)
        .Include(i => i.WitnessStatements)
        .Include(i => i.CapaActions).ThenInclude(c => c.AssignedTo);

    public async Task<IActionResult> Details(int id)
    {
        var inv = await FullQuery().FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return NotFound();

        ViewBag.Evidence = await _db.Evidences
            .Where(e => e.IncidentId == inv.IncidentId && (e.InvestigationId == null || e.InvestigationId == id))
            .OrderBy(e => e.UploadedOn).ToListAsync();
        return View(inv);
    }

    // Downloadable PDF investigation report
    public async Task<IActionResult> Report(int id)
    {
        var inv = await FullQuery().FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return NotFound();

        var evidence = await _db.Evidences.Where(e => e.IncidentId == inv.IncidentId).ToListAsync();
        return File(_pdf.InvestigationReport(inv, evidence), "application/pdf", $"investigation-report-{id}.pdf");
    }

    public async Task<IActionResult> Create(int incidentId)
    {
        var incident = await _db.Incidents.FindAsync(incidentId);
        if (incident == null) return NotFound();

        await LoadOfficersAsync();
        ViewBag.IncidentTitle = incident.Title;
        return View(new Investigation { IncidentId = incidentId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("IncidentId,InvestigatorUserId,RootCause,ContributingFactors,CorrectiveAction,ResponsibleParty,ResponsibilityFinding,DueDate")] Investigation inv)
    {
        var incident = await _db.Incidents.FindAsync(inv.IncidentId);
        if (incident == null) return NotFound();

        if (inv.DueDate.Date < DateTime.Today)
            ModelState.AddModelError(nameof(inv.DueDate), "Due date cannot be in the past.");

        var officer = await _db.Users.FindAsync(inv.InvestigatorUserId);
        if (officer == null && inv.InvestigatorUserId > 0)
            ModelState.AddModelError(nameof(inv.InvestigatorUserId), "Selected officer not found.");

        if (!ModelState.IsValid)
        {
            await LoadOfficersAsync(inv.InvestigatorUserId);
            ViewBag.IncidentTitle = incident.Title;
            return View(inv);
        }

        inv.Investigator = officer!.FullName;
        inv.Status = InvestigationStatus.Open;
        inv.CreatedOn = DateTime.Now;
        incident.Status = IncidentStatus.UnderInvestigation;
        _db.Investigations.Add(inv);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Investigation opened and officer assigned.";
        return RedirectToAction(nameof(Details), new { id = inv.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var inv = await _db.Investigations.Include(i => i.Incident).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null) return NotFound();
        await LoadOfficersAsync(inv.InvestigatorUserId);
        ViewBag.IncidentTitle = inv.Incident?.Title;
        return View(inv);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,InvestigatorUserId,RootCause,ContributingFactors,CorrectiveAction,ResponsibleParty,ResponsibilityFinding,DueDate,Status")] Investigation model)
    {
        var inv = await _db.Investigations.Include(i => i.Incident).FirstOrDefaultAsync(i => i.Id == id);
        if (inv == null || id != model.Id) return NotFound();

        if (model.Status == InvestigationStatus.Completed &&
            (string.IsNullOrWhiteSpace(model.RootCause) || string.IsNullOrWhiteSpace(model.ResponsibilityFinding)))
            ModelState.AddModelError("", "Root cause and responsibility finding are required to complete an investigation.");

        var officer = await _db.Users.FindAsync(model.InvestigatorUserId);
        if (officer == null && model.InvestigatorUserId > 0)
            ModelState.AddModelError(nameof(model.InvestigatorUserId), "Selected officer not found.");

        if (!ModelState.IsValid)
        {
            await LoadOfficersAsync(model.InvestigatorUserId);
            ViewBag.IncidentTitle = inv.Incident?.Title;
            return View(model);
        }

        inv.InvestigatorUserId = model.InvestigatorUserId;
        inv.Investigator = officer!.FullName;
        inv.RootCause = model.RootCause;
        inv.ContributingFactors = model.ContributingFactors;
        inv.CorrectiveAction = model.CorrectiveAction;
        inv.ResponsibleParty = model.ResponsibleParty;
        inv.ResponsibilityFinding = model.ResponsibilityFinding;
        inv.DueDate = model.DueDate;
        inv.Status = model.Status;

        if (model.Status == InvestigationStatus.Completed)
        {
            inv.CompletedOn ??= DateTime.Now;
            if (inv.Incident != null) inv.Incident.Status = IncidentStatus.Closed;
        }
        else
        {
            inv.CompletedOn = null;
            if (inv.Incident != null) inv.Incident.Status = IncidentStatus.UnderInvestigation;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Investigation updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddWitness([Bind("InvestigationId,WitnessName,Designation,Statement")] WitnessStatement w)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Witness name and statement are required.";
            return RedirectToAction(nameof(Details), new { id = w.InvestigationId });
        }

        w.StatementDate = DateTime.Now;
        _db.WitnessStatements.Add(w);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Witness statement recorded.";
        return RedirectToAction(nameof(Details), new { id = w.InvestigationId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteWitness(int id, int investigationId)
    {
        var w = await _db.WitnessStatements.FindAsync(id);
        if (w != null) { _db.WitnessStatements.Remove(w); await _db.SaveChangesAsync(); }
        return RedirectToAction(nameof(Details), new { id = investigationId });
    }

    private async Task LoadOfficersAsync(int? selected = null)
    {
        var officers = await _db.Users.Where(u => u.Role == Roles.Admin || u.Role == Roles.SafetyOfficer)
            .OrderBy(u => u.FullName).ToListAsync();
        ViewBag.Officers = new SelectList(officers, "Id", "FullName", selected);
    }
}
