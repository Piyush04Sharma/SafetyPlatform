using System.ComponentModel.DataAnnotations;

namespace SafetyPlatform.Models;

public class Incident
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [Required, StringLength(2000)]
    public string Description { get; set; } = "";

    [Required, Display(Name = "Incident Date & Time")]
    public DateTime IncidentDate { get; set; } = DateTime.Now;

    [Required, StringLength(150), Display(Name = "Location / Area")]
    public string Location { get; set; } = "";

    public IncidentSeverity Severity { get; set; } = IncidentSeverity.Low;
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;

    [Range(1, int.MaxValue, ErrorMessage = "Select a department")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    [Display(Name = "Affected Worker")]
    public int? WorkerId { get; set; }
    public Worker? Worker { get; set; }

    public int? ReportedByUserId { get; set; }
    public User? ReportedBy { get; set; }

    public ICollection<Evidence> Evidences { get; set; } = new List<Evidence>();
    public ICollection<Investigation> Investigations { get; set; } = new List<Investigation>();
}
