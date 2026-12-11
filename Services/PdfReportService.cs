using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SafetyPlatform.Models;

namespace SafetyPlatform.Services;

/// <summary>Generates PDF exports with QuestPDF (Community licence).</summary>
public class PdfReportService
{
    public byte[] MonthlyIncidents(ReportBundle b) => Table("Monthly Incident Report", "Incidents per month, split by severity",
        new[] { "Month", "Total", "Low", "Medium", "High", "Critical" },
        b.Monthly.Select(m => new[] { m.Month, m.Total.ToString(), m.Low.ToString(), m.Medium.ToString(), m.High.ToString(), m.Critical.ToString() }).ToList());

    public byte[] Trends(ReportBundle b) => Table("Accident Trends", "Serious incidents (High + Critical) and total by month",
        new[] { "Month", "Total incidents", "Serious (High+Critical)", "Trend vs previous month" },
        b.Monthly.Select((m, i) => new[]
        {
            m.Month, m.Total.ToString(), (m.High + m.Critical).ToString(),
            i == 0 ? "-" : (m.Total > b.Monthly[i - 1].Total ? "Increasing" : m.Total < b.Monthly[i - 1].Total ? "Decreasing" : "Stable")
        }).ToList());

    public byte[] DepartmentCompliance(ReportBundle b) => Table("Department-wise Safety Compliance", "Pass when overall compliance is 80% or more",
        new[] { "Department", "Incidents", "Inspection score %", "PPE pass rate %", "Overall %", "Status" },
        b.Departments.Select(d => new[] { d.Department, d.Incidents.ToString(), d.InspectionScore.ToString("0.#"), d.PpePassRate.ToString("0.#"), d.Overall.ToString("0.#"), d.Status }).ToList());

    public byte[] Violations(ReportBundle b) => Table("Employee Safety Violations", "Workers who failed PPE verification",
        new[] { "Emp. code", "Worker", "Department", "Violations", "Last violation", "PPE missing" },
        b.Violations.Select(v => new[] { v.EmployeeCode, v.Worker, v.Department, v.Violations.ToString(), v.Last.ToString("dd MMM yyyy"), v.Items }).ToList());

    private static byte[] Table(string title, string subtitle, string[] headers, List<string[]> rows)
    {
        if (rows.Count == 0)
        {
            var empty = new string[headers.Length];
            Array.Fill(empty, "");
            empty[0] = "No data";
            rows.Add(empty);
        }

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Column(h =>
            {
                h.Item().Text("SafeGuard - " + title).FontSize(18).Bold().FontColor(Colors.Blue.Darken3);
                h.Item().Text(subtitle + "  |  Generated " + DateTime.Now.ToString("dd MMM yyyy HH:mm")).FontSize(9).FontColor(Colors.Grey.Darken1);
            });

            page.Content().PaddingVertical(10).Table(t =>
            {
                t.ColumnsDefinition(c => { foreach (var _ in headers) c.RelativeColumn(); });
                t.Header(h => { foreach (var hd in headers) h.Cell().Background(Colors.Grey.Lighten2).Padding(4).Text(hd).Bold(); });
                foreach (var r in rows)
                    foreach (var cell in r)
                        t.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten1).Padding(4).Text(cell);
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span("Page ");
                x.CurrentPageNumber();
                x.Span(" of ");
                x.TotalPages();
            });
        })).GeneratePdf();
    }

    public byte[] InvestigationReport(Investigation inv, List<Evidence> evidence)
    {
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(35);
            page.DefaultTextStyle(x => x.FontSize(10));

            page.Header().Column(h =>
            {
                h.Item().Text("Incident Investigation Report").FontSize(20).Bold().FontColor(Colors.Blue.Darken3);
                h.Item().Text($"Report #{inv.Id}  |  Generated {DateTime.Now:dd MMM yyyy HH:mm}").FontSize(9).FontColor(Colors.Grey.Darken1);
            });

            page.Content().PaddingVertical(10).Column(col =>
            {
                col.Spacing(6);
                Heading(col, "Incident");
                col.Item().Text($"{inv.Incident?.Title}  (#{inv.IncidentId})").Bold();
                col.Item().Text($"Date: {inv.Incident?.IncidentDate:dd MMM yyyy HH:mm}   Location: {inv.Incident?.Location}");
                col.Item().Text($"Department: {inv.Incident?.Department?.Name}   Severity: {inv.Incident?.Severity}   Affected worker: {inv.Incident?.Worker?.FullName ?? "-"}");
                col.Item().Text(inv.Incident?.Description ?? "");

                Heading(col, "Investigation");
                col.Item().Text($"Investigation officer: {inv.Investigator}   Status: {inv.Status}   Due: {inv.DueDate:dd MMM yyyy}");

                Heading(col, "Root cause");
                col.Item().Text(Or(inv.RootCause));
                Heading(col, "Contributing factors");
                col.Item().Text(Or(inv.ContributingFactors));

                Heading(col, "Responsibility determination");
                col.Item().Text($"Responsible party: {Or(inv.ResponsibleParty)}");
                col.Item().Text(Or(inv.ResponsibilityFinding));

                Heading(col, "Witness statements");
                if (inv.WitnessStatements.Count == 0) col.Item().Text("-");
                foreach (var w in inv.WitnessStatements)
                {
                    col.Item().Text($"{w.WitnessName} ({w.Designation ?? "-"}) - {w.StatementDate:dd MMM yyyy}").Bold();
                    col.Item().Text(w.Statement);
                }

                Heading(col, "Corrective and preventive actions");
                if (inv.CapaActions.Count == 0) col.Item().Text("-");
                foreach (var c in inv.CapaActions)
                    col.Item().Text($"- {c.Description} | Assigned to: {c.AssignedTo?.FullName ?? "-"} | Due {c.DueDate:dd MMM yyyy} | {c.Status}" +
                                    (c.Status == CapaStatus.Verified ? $" | Verified by {c.VerifiedBy} ({(c.IssueResolved ? "issue resolved" : "not resolved")})" : ""));

                Heading(col, "Evidence files");
                if (evidence.Count == 0) col.Item().Text("-");
                foreach (var e in evidence)
                    col.Item().Text($"- {e.FileName} (uploaded {e.UploadedOn:dd MMM yyyy} by {e.UploadedBy})");
            });

            page.Footer().AlignCenter().Text(x =>
            {
                x.Span("SafeGuard - Page ");
                x.CurrentPageNumber();
                x.Span(" of ");
                x.TotalPages();
            });
        })).GeneratePdf();
    }

    private static void Heading(ColumnDescriptor col, string text) =>
        col.Item().PaddingTop(6).BorderBottom(1).BorderColor(Colors.Blue.Darken3).Text(text).FontSize(12).Bold().FontColor(Colors.Blue.Darken3);

    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? "-" : s;
}
