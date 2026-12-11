using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Data;
using SafetyPlatform.Models;

namespace SafetyPlatform.Services;

public record MonthRow(string Month, int Total, int Low, int Medium, int High, int Critical);
public record DeptRow(string Department, int Incidents, double InspectionScore, double PpePassRate, double Overall, string Status);
public record ViolationRow(string EmployeeCode, string Worker, string Department, int Violations, DateTime Last, string Items);

public class ReportBundle
{
    public List<MonthRow> Monthly { get; set; } = new();
    public List<DeptRow> Departments { get; set; } = new();
    public List<ViolationRow> Violations { get; set; } = new();
}

public class ReportService
{
    private readonly AppDbContext _db;
    public ReportService(AppDbContext db) => _db = db;

    public async Task<ReportBundle> BuildAsync(int months = 12)
    {
        var today = DateTime.Today;
        var start = new DateTime(today.Year, today.Month, 1).AddMonths(-(months - 1));
        var bundle = new ReportBundle();

        // monthly incident report + accident trend (by severity)
        var incidents = await _db.Incidents.Where(i => i.IncidentDate >= start).ToListAsync();
        for (var k = 0; k < months; k++)
        {
            var m = start.AddMonths(k);
            var inMonth = incidents.Where(i => i.IncidentDate.Year == m.Year && i.IncidentDate.Month == m.Month).ToList();
            bundle.Monthly.Add(new MonthRow(m.ToString("MMM yyyy"), inMonth.Count,
                inMonth.Count(i => i.Severity == IncidentSeverity.Low),
                inMonth.Count(i => i.Severity == IncidentSeverity.Medium),
                inMonth.Count(i => i.Severity == IncidentSeverity.High),
                inMonth.Count(i => i.Severity == IncidentSeverity.Critical)));
        }

        // department-wise compliance
        var departments = await _db.Departments.OrderBy(d => d.Name).ToListAsync();
        var incidentDepts = await _db.Incidents.Select(i => i.DepartmentId).ToListAsync();
        var inspections = await _db.Inspections.ToListAsync();
        var ppe = await _db.PpeChecks.Include(p => p.Worker).ToListAsync();

        foreach (var d in departments)
        {
            var ins = inspections.Where(i => i.DepartmentId == d.Id).Select(i => i.Score).ToList();
            var pp = ppe.Where(p => p.Worker != null && p.Worker.DepartmentId == d.Id).ToList();
            var insScore = ins.Count == 0 ? 0 : Math.Round(ins.Average(), 1);
            var ppeRate = pp.Count == 0 ? 0 : Math.Round(pp.Count(p => p.IsPass) * 100.0 / pp.Count, 1);

            var parts = new List<double>();
            if (ins.Count > 0) parts.Add(insScore);
            if (pp.Count > 0) parts.Add(ppeRate);
            var overall = parts.Count == 0 ? 0 : Math.Round(parts.Average(), 1);

            var status = parts.Count == 0 ? "No data" : overall >= 80 ? "Pass" : "Fail";
            bundle.Departments.Add(new DeptRow(d.Name, incidentDepts.Count(x => x == d.Id), insScore, ppeRate, overall, status));
        }

        // employee safety violations (failed PPE checks)
        var fails = await _db.PpeChecks.Include(p => p.Worker).ThenInclude(w => w!.Department).ToListAsync();
        bundle.Violations = fails.Where(p => !p.IsPass && p.Worker != null)
            .GroupBy(p => p.WorkerId)
            .Select(g => new ViolationRow(g.First().Worker!.EmployeeCode, g.First().Worker!.FullName,
                g.First().Worker!.Department?.Name ?? "-", g.Count(), g.Max(x => x.CheckDate),
                string.Join(", ", g.SelectMany(x => x.MissingItems.Split(", ")).Distinct())))
            .OrderByDescending(v => v.Violations).ToList();

        return bundle;
    }
}
