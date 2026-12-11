using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;

namespace SafetyPlatform.Controllers;

[Authorize(Roles = Roles.Staff)]
public class TrainingController : Controller
{
    private readonly AppDbContext _db;
    public TrainingController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.TrainingSessions.Include(t => t.Attendances).OrderByDescending(t => t.ScheduledOn).ToListAsync());

    public IActionResult Create() => View(new TrainingSession());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,ScheduledOn,Trainer,Location,DurationHours,ValidityMonths")] TrainingSession session)
    {
        if (!ModelState.IsValid) return View(session);

        _db.TrainingSessions.Add(session);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Training scheduled.";
        return RedirectToAction(nameof(Details), new { id = session.Id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var session = await _db.TrainingSessions
            .Include(t => t.Attendances).ThenInclude(a => a.Worker).ThenInclude(w => w!.Department)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (session == null) return NotFound();

        var enrolled = session.Attendances.Select(a => a.WorkerId).ToList();
        var available = await _db.Workers.Where(w => !enrolled.Contains(w.Id)).OrderBy(w => w.FullName).ToListAsync();
        ViewBag.Available = new SelectList(available, "Id", "FullName");
        return View(session);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(int sessionId, int workerId)
    {
        if (workerId > 0 && !await _db.TrainingAttendances.AnyAsync(a => a.TrainingSessionId == sessionId && a.WorkerId == workerId))
        {
            _db.TrainingAttendances.Add(new TrainingAttendance { TrainingSessionId = sessionId, WorkerId = workerId });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Worker enrolled.";
        }
        return RedirectToAction(nameof(Details), new { id = sessionId });
    }

    // result = completed | failed | absent
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mark(int id, string result)
    {
        var a = await _db.TrainingAttendances.Include(x => x.TrainingSession).Include(x => x.Worker)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (a == null || a.TrainingSession == null || a.Worker == null) return NotFound();

        var session = a.TrainingSession;
        switch (result)
        {
            case "completed":
                a.Attended = true;
                a.Passed = true;
                a.CompletedOn = session.ScheduledOn.Date <= DateTime.Today ? session.ScheduledOn.Date : DateTime.Today;
                a.ExpiryDate = a.CompletedOn.Value.AddMonths(session.ValidityMonths);

                // keep the worker's certification record up to date
                a.Worker.TrainingCertified = true;
                if (a.Worker.CertificationExpiry == null || a.Worker.CertificationExpiry < a.ExpiryDate)
                    a.Worker.CertificationExpiry = a.ExpiryDate;
                break;
            case "failed":
                a.Attended = true; a.Passed = false; a.CompletedOn = null; a.ExpiryDate = null;
                break;
            default:
                a.Attended = false; a.Passed = false; a.CompletedOn = null; a.ExpiryDate = null;
                break;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Attendance recorded.";
        return RedirectToAction(nameof(Details), new { id = session.Id });
    }

    // Certification expiry tracker
    public async Task<IActionResult> Certifications()
    {
        var list = await _db.TrainingAttendances.Include(a => a.Worker).ThenInclude(w => w!.Department)
            .Include(a => a.TrainingSession)
            .Where(a => a.Passed && a.ExpiryDate != null)
            .OrderBy(a => a.ExpiryDate).ToListAsync();
        return View(list);
    }
}
