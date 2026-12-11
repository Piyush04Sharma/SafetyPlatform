using SafetyPlatform.Models;

namespace SafetyPlatform.ViewModels;

public class DashboardViewModel
{
    public int TotalEmployees { get; set; }
    public int TotalIncidents { get; set; }
    public int OpenIncidents { get; set; }
    public int CriticalIncidents { get; set; }
    public int IncidentsThisMonth { get; set; }
    public int PendingInvestigations { get; set; }
    public int OverdueInvestigations { get; set; }
    public int PendingCapa { get; set; }
    public int ExpiringCertifications { get; set; }
    public double AvgInspectionScore { get; set; }
    public double PpePassRate { get; set; }
    public double CompliancePercent { get; set; }
    public int DaysSinceSeriousIncident { get; set; }
    public Dictionary<string, int> BySeverity { get; set; } = new();
    public Dictionary<string, int> ByDepartment { get; set; } = new();
    public List<string> MonthLabels { get; set; } = new();
    public List<int> MonthCounts { get; set; } = new();
    public List<Incident> Recent { get; set; } = new();
}

public class WorkerProfileViewModel
{
    public Worker Worker { get; set; } = new();
    public List<TrainingAttendance> Training { get; set; } = new();
    public List<PpeCheck> PpeChecks { get; set; } = new();
    public List<Incident> Incidents { get; set; } = new();
}
