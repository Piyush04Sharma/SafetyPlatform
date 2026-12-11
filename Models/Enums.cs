namespace SafetyPlatform.Models;

public enum IncidentSeverity { Low, Medium, High, Critical }
public enum IncidentStatus { Reported, UnderInvestigation, Closed }
public enum InvestigationStatus { Open, InProgress, Completed }
public enum CapaStatus { Pending, InProgress, Completed, Verified }

public static class Roles
{
    public const string Admin = "Admin";
    public const string SafetyOfficer = "SafetyOfficer";
    public const string Employee = "Employee";
    public const string Staff = "Admin,SafetyOfficer";
}
