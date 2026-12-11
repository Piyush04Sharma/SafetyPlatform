using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SafetyPlatform.Models;

public class Inspection
{
    public int Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a department")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    [Required, StringLength(100), Display(Name = "Inspector")]
    public string InspectorName { get; set; } = "";

    [DataType(DataType.Date), Display(Name = "Inspection Date")]
    public DateTime InspectionDate { get; set; } = DateTime.Today;

    [Display(Name = "PPE worn correctly")] public bool PpeCompliant { get; set; }
    [Display(Name = "Fire exits clear")] public bool FireExitsClear { get; set; }
    [Display(Name = "Machine guarding in place")] public bool MachineGuarding { get; set; }
    [Display(Name = "Emergency equipment available")] public bool EmergencyEquipment { get; set; }
    [Display(Name = "Housekeeping satisfactory")] public bool Housekeeping { get; set; }
    [Display(Name = "Safety signage visible")] public bool SignageVisible { get; set; }

    [StringLength(1000)]
    public string? Remarks { get; set; }

    /// <summary>Compliance score (0-100) = checklist items passed / total items.</summary>
    [NotMapped]
    public double Score =>
        new[] { PpeCompliant, FireExitsClear, MachineGuarding, EmergencyEquipment, Housekeeping, SignageVisible }
            .Count(x => x) * 100.0 / 6;

    /// <summary>Pass when at least 5 of the 6 checklist items are satisfied (score >= 80%).</summary>
    [NotMapped]
    public string Status => Score >= 80 ? "Pass" : "Fail";
}
