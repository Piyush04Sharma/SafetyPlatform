using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers;

[Authorize(Roles = Roles.Staff)]
public class ReportsController : Controller
{
    private readonly ReportService _reports;
    private readonly PdfReportService _pdf;

    public ReportsController(ReportService reports, PdfReportService pdf)
    {
        _reports = reports;
        _pdf = pdf;
    }

    public async Task<IActionResult> Index() => View(await _reports.BuildAsync(12));

    // /Reports/Pdf?type=monthly|trends|departments|violations
    public async Task<IActionResult> Pdf(string type)
    {
        var data = await _reports.BuildAsync(12);
        var bytes = type switch
        {
            "monthly" => _pdf.MonthlyIncidents(data),
            "trends" => _pdf.Trends(data),
            "departments" => _pdf.DepartmentCompliance(data),
            "violations" => _pdf.Violations(data),
            _ => null
        };
        if (bytes == null) return NotFound();
        return File(bytes, "application/pdf", $"{type}-report-{DateTime.Now:yyyyMMdd}.pdf");
    }
}
