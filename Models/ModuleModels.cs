using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafetyPlatform.Models;

/// <summary>Uploaded file (photo / PDF) attached to an incident, optionally tagged to an investigation.</summary>
public class Evidence
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public int? InvestigationId { get; set; }          // plain tag, no FK (avoids multiple cascade paths)
    public string FileName { get; set; } = "";
    public string StoredFileName { get; set; } = "";
    public string? UploadedBy { get; set; }
    public DateTime UploadedOn { get; set; } = DateTime.Now;
}

public class WitnessStatement
{
    public int Id { get; set; }
    public int InvestigationId { get; set; }
    public Investigation? Investigation { get; set; }

    [Required, Display(Name = "Witness Name"), StringLength(100)]
    public string WitnessName { get; set; } = "";

    [StringLength(100)]
    public string? Designation { get; set; }

    [Required, StringLength(3000)]
    public string Statement { get; set; } = "";

    public DateTime StatementDate { get; set; } = DateTime.Now;
}

/// <summary>Corrective and Preventive Action (CAPA) task.</summary>
public class CapaAction
{
    public int Id { get; set; }
    public int InvestigationId { get; set; }
    public Investigation? Investigation { get; set; }

    [Required, StringLength(1000)]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Assign a responsible employee"), Display(Name = "Responsible Employee")]
    public int? AssignedToWorkerId { get; set; }
    public Worker? AssignedTo { get; set; }

    [DataType(DataType.Date), Display(Name = "Deadline")]
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);

    public CapaStatus Status { get; set; } = CapaStatus.Pending;

    [Display(Name = "Completion Notes"), StringLength(1000)]
    public string? CompletionNotes { get; set; }

    [Display(Name = "Issue resolved?")]
    public bool IssueResolved { get; set; }

    public string? VerifiedBy { get; set; }
    public DateTime? VerifiedOn { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.Now;

    [NotMapped]
    public bool IsOverdue => Status != CapaStatus.Completed && Status != CapaStatus.Verified && DueDate.Date < DateTime.Today;
}

/// <summary>Per-worker PPE verification (helmet, gloves, shoes, jacket).</summary>
public class PpeCheck
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a worker")]
    [Display(Name = "Worker")]
    public int WorkerId { get; set; }
    public Worker? Worker { get; set; }

    [DataType(DataType.Date), Display(Name = "Check Date")]
    public DateTime CheckDate { get; set; } = DateTime.Today;

    [Display(Name = "Helmet")] public bool HelmetWorn { get; set; }
    [Display(Name = "Gloves")] public bool GlovesWorn { get; set; }
    [Display(Name = "Safety Shoes")] public bool SafetyShoesWorn { get; set; }
    [Display(Name = "Safety Jacket")] public bool SafetyJacketWorn { get; set; }

    [Required, Display(Name = "Inspector"), StringLength(100)]
    public string InspectorName { get; set; } = "";

    [StringLength(500)]
    public string? Remarks { get; set; }

    [NotMapped] public bool IsPass => HelmetWorn && GlovesWorn && SafetyShoesWorn && SafetyJacketWorn;
    [NotMapped] public string Result => IsPass ? "Pass" : "Fail";

    [NotMapped]
    public string MissingItems
    {
        get
        {
            var m = new List<string>();
            if (!HelmetWorn) m.Add("Helmet");
            if (!GlovesWorn) m.Add("Gloves");
            if (!SafetyShoesWorn) m.Add("Shoes");
            if (!SafetyJacketWorn) m.Add("Jacket");
            return m.Count == 0 ? "-" : string.Join(", ", m);
        }
    }
}

public class TrainingSession
{
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Title { get; set; } = "";

    [Display(Name = "Scheduled On")]
    public DateTime ScheduledOn { get; set; } = DateTime.Today.AddDays(7).AddHours(10);

    [Required, StringLength(100)]
    public string Trainer { get; set; } = "";

    [StringLength(150)]
    public string? Location { get; set; }

    [Range(1, 40), Display(Name = "Duration (hours)")]
    public int DurationHours { get; set; } = 2;

    [Range(1, 60), Display(Name = "Certificate validity (months)")]
    public int ValidityMonths { get; set; } = 12;

    public ICollection<TrainingAttendance> Attendances { get; set; } = new List<TrainingAttendance>();
}

public class TrainingAttendance
{
    public int Id { get; set; }
    public int TrainingSessionId { get; set; }
    public TrainingSession? TrainingSession { get; set; }
    public int WorkerId { get; set; }
    public Worker? Worker { get; set; }

    public bool Attended { get; set; }
    public bool Passed { get; set; }
    public DateTime? CompletedOn { get; set; }
    public DateTime? ExpiryDate { get; set; }
}
