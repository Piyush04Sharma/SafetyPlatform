using System.ComponentModel.DataAnnotations;

namespace SafetyPlatform.Models;

public class Investigation
{
    public int Id { get; set; }

    public int IncidentId { get; set; }
    public Incident? Incident { get; set; }

    [Display(Name = "Investigation Officer")]
    [Range(1, int.MaxValue, ErrorMessage = "Assign an investigation officer")]
    public int InvestigatorUserId { get; set; }
    public User? InvestigatorUser { get; set; }

    /// <summary>Officer name snapshot (kept for reports).</summary>
    public string Investigator { get; set; } = "";

    [Display(Name = "Root Cause"), StringLength(2000)]
    public string? RootCause { get; set; }

    [Display(Name = "Contributing Factors"), StringLength(2000)]
    public string? ContributingFactors { get; set; }

    [Display(Name = "Corrective / Preventive Summary"), StringLength(2000)]
    public string? CorrectiveAction { get; set; }

    [Display(Name = "Responsible Party"), StringLength(200)]
    public string? ResponsibleParty { get; set; }

    [Display(Name = "Responsibility Finding"), StringLength(2000)]
    public string? ResponsibilityFinding { get; set; }

    [DataType(DataType.Date), Display(Name = "Due Date")]
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);

    public InvestigationStatus Status { get; set; } = InvestigationStatus.Open;
    public DateTime CreatedOn { get; set; } = DateTime.Now;
    public DateTime? CompletedOn { get; set; }

    public ICollection<WitnessStatement> WitnessStatements { get; set; } = new List<WitnessStatement>();
    public ICollection<CapaAction> CapaActions { get; set; } = new List<CapaAction>();
}
