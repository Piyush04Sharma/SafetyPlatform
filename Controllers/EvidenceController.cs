using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers;

[Authorize]
public class EvidenceController : Controller
{
    private readonly AppDbContext _db;
    private readonly IEvidenceService _evidence;

    public EvidenceController(AppDbContext db, IEvidenceService evidence)
    {
        _db = db;
        _evidence = evidence;
    }

    // Only logged-in users can open evidence files
    public async Task<IActionResult> Download(int id)
    {
        var e = await _db.Evidences.FindAsync(id);
        if (e == null) return NotFound();

        var path = _evidence.GetPath(e);
        if (!System.IO.File.Exists(path)) return NotFound();

        var type = Path.GetExtension(e.StoredFileName).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };
        return PhysicalFile(path, type);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Upload(int incidentId, int? investigationId, List<IFormFile> files)
    {
        if (!await _db.Incidents.AnyAsync(i => i.Id == incidentId)) return NotFound();

        var (saved, errors) = await _evidence.SaveAsync(files, incidentId, investigationId, User.Identity?.Name ?? "unknown");
        if (saved > 0) TempData["Success"] = $"{saved} file(s) uploaded.";
        if (errors.Count > 0) TempData["Error"] = string.Join(" ", errors);
        if (saved == 0 && errors.Count == 0) TempData["Error"] = "Please choose at least one file.";

        return investigationId.HasValue
            ? RedirectToAction("Details", "Investigations", new { id = investigationId })
            : RedirectToAction("Details", "Incidents", new { id = incidentId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Staff)]
    public async Task<IActionResult> Delete(int id)
    {
        var e = await _db.Evidences.FindAsync(id);
        if (e == null) return NotFound();

        var incidentId = e.IncidentId;
        var invId = e.InvestigationId;
        _evidence.Delete(e);
        _db.Evidences.Remove(e);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Evidence removed.";

        return invId.HasValue
            ? RedirectToAction("Details", "Investigations", new { id = invId })
            : RedirectToAction("Details", "Incidents", new { id = incidentId });
    }
}
