using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;
using SafetyPlatform.ViewModels;

namespace SafetyPlatform.Services;

public interface IIncidentService
{
    Task<List<Incident>> GetFilteredAsync(string? search, IncidentSeverity? severity, IncidentStatus? status);
    Task<Incident?> GetAsync(int id);
    Task<Incident> CreateAsync(Incident incident);
    Task<bool> UpdateAsync(Incident incident);
    Task<bool> DeleteAsync(int id);
    Task<DashboardViewModel> GetDashboardAsync();
}

public class IncidentService : IIncidentService
{
    private readonly AppDbContext _db;
    public IncidentService(AppDbContext db) => _db = db;   // injected by the DI container

    public async Task<List<Incident>> GetFilteredAsync(string? search, IncidentSeverity? severity, IncidentStatus? status)
    {
        var q = _db.Incidents.Include(i => i.Department).Include(i => i.Worker).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(i => i.Title.Contains(search) || i.Location.Contains(search) || i.Description.Contains(search));
        if (severity.HasValue) q = q.Where(i => i.Severity == severity.Value);
        if (status.HasValue) q = q.Where(i => i.Status == status.Value);

        return await q.OrderByDescending(i => i.IncidentDate).ToListAsync();
    }

    public Task<Incident?> GetAsync(int id) =>
        _db.Incidents.Include(i => i.Department).Include(i => i.Worker).Include(i => i.ReportedBy)
            .Include(i => i.Investigations).Include(i => i.Evidences)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<Incident> CreateAsync(Incident incident)
    {
        _db.Incidents.Add(incident);
        await _db.SaveChangesAsync();
        return incident;
    }

    public async Task<bool> UpdateAsync(Incident incident)
    {
        var existing = await _db.Incidents.FindAsync(incident.Id);
        if (existing == null) return false;

        existing.Title = incident.Title;
        existing.Description = incident.Description;
        existing.IncidentDate = incident.IncidentDate;
        existing.Location = incident.Location;
        existing.Severity = incident.Severity;
        existing.Status = incident.Status;
        existing.DepartmentId = incident.DepartmentId;
        existing.WorkerId = incident.WorkerId;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existing = await _db.Incidents.FindAsync(id);
        if (existing == null) return false;
        _db.Incidents.Remove(existing);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<DashboardViewModel> GetDashboardAsync()
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var soon = now.AddDays(30);

        var vm = new DashboardViewModel
        {
            TotalEmployees = await _db.Workers.CountAsync(),
            TotalIncidents = await _db.Incidents.CountAsync(),
            OpenIncidents = await _db.Incidents.CountAsync(i => i.Status != IncidentStatus.Closed),
            CriticalIncidents = await _db.Incidents.CountAsync(i => i.Severity == IncidentSeverity.Critical),
            IncidentsThisMonth = await _db.Incidents.CountAsync(i => i.IncidentDate >= monthStart),
            PendingInvestigations = await _db.Investigations.CountAsync(x => x.Status != InvestigationStatus.Completed),
            OverdueInvestigations = await _db.Investigations.CountAsync(x => x.Status != InvestigationStatus.Completed && x.DueDate < now),
            PendingCapa = await _db.CapaActions.CountAsync(c => c.Status != CapaStatus.Verified),
            ExpiringCertifications = await _db.Workers.CountAsync(w => !w.TrainingCertified || (w.CertificationExpiry != null && w.CertificationExpiry <= soon)),
        };

        // Safety compliance % = average of area-inspection score and PPE pass rate
        var scores = (await _db.Inspections.ToListAsync()).Select(i => i.Score).ToList();
        vm.AvgInspectionScore = scores.Count == 0 ? 0 : Math.Round(scores.Average(), 1);
        var ppe = await _db.PpeChecks.ToListAsync();
        vm.PpePassRate = ppe.Count == 0 ? 0 : Math.Round(ppe.Count(p => p.IsPass) * 100.0 / ppe.Count, 1);
        var parts = new List<double>();
        if (scores.Count > 0) parts.Add(vm.AvgInspectionScore);
        if (ppe.Count > 0) parts.Add(vm.PpePassRate);
        vm.CompliancePercent = parts.Count == 0 ? 0 : Math.Round(parts.Average(), 1);

        var lastSerious = await _db.Incidents
            .Where(i => i.Severity == IncidentSeverity.High || i.Severity == IncidentSeverity.Critical)
            .OrderByDescending(i => i.IncidentDate)
            .Select(i => (DateTime?)i.IncidentDate)
            .FirstOrDefaultAsync();
        vm.DaysSinceSeriousIncident = lastSerious.HasValue ? (int)(now - lastSerious.Value).TotalDays : 0;

        var sev = await _db.Incidents.GroupBy(i => i.Severity).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
        foreach (var s in Enum.GetValues<IncidentSeverity>())
            vm.BySeverity[s.ToString()] = sev.FirstOrDefault(x => x.Key == s)?.Count ?? 0;

        var dept = await _db.Incidents.GroupBy(i => i.Department!.Name)
            .Select(g => new { Name = g.Key, Count = g.Count() }).OrderByDescending(x => x.Count).ToListAsync();
        foreach (var d in dept) vm.ByDepartment[d.Name] = d.Count;

        // monthly incident reports (last 6 months)
        var from = monthStart.AddMonths(-5);
        var dates = await _db.Incidents.Where(i => i.IncidentDate >= from).Select(i => i.IncidentDate).ToListAsync();
        for (var k = 0; k < 6; k++)
        {
            var m = from.AddMonths(k);
            vm.MonthLabels.Add(m.ToString("MMM yyyy"));
            vm.MonthCounts.Add(dates.Count(d => d.Year == m.Year && d.Month == m.Month));
        }

        vm.Recent = await _db.Incidents.Include(i => i.Department)
            .OrderByDescending(i => i.IncidentDate).Take(5).ToListAsync();

        return vm;
    }
}
