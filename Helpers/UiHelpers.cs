using SafetyPlatform.Models;

namespace SafetyPlatform.Helpers;

public static class UiHelpers
{
    public static string SeverityClass(IncidentSeverity s) => s switch
    {
        IncidentSeverity.Low => "bg-success",
        IncidentSeverity.Medium => "bg-warning text-dark",
        IncidentSeverity.High => "bg-orange text-white",
        IncidentSeverity.Critical => "bg-danger",
        _ => "bg-secondary"
    };

    public static string StatusClass(IncidentStatus s) => s switch
    {
        IncidentStatus.Reported => "bg-info text-dark",
        IncidentStatus.UnderInvestigation => "bg-primary",
        IncidentStatus.Closed => "bg-secondary",
        _ => "bg-secondary"
    };

    public static string ScoreClass(double score) =>
        score >= 80 ? "text-success" : score >= 50 ? "text-warning" : "text-danger";
}
