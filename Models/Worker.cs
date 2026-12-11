using System.ComponentModel.DataAnnotations;

namespace SafetyPlatform.Models;

public class Worker
{
    public int Id { get; set; }

    [Required, Display(Name = "Employee Code"), StringLength(20)]
    public string EmployeeCode { get; set; } = "";

    [Required, Display(Name = "Full Name"), StringLength(100)]
    public string FullName { get; set; } = "";

    [StringLength(100)]
    public string? Designation { get; set; }

    [Display(Name = "Assigned Work Location"), StringLength(150)]
    public string? WorkLocation { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Select a department")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    [DataType(DataType.Date), Display(Name = "Join Date")]
    public DateTime JoinDate { get; set; } = DateTime.Today;

    [Display(Name = "Safety Training Certified")]
    public bool TrainingCertified { get; set; }

    [DataType(DataType.Date), Display(Name = "Certification Expiry")]
    public DateTime? CertificationExpiry { get; set; }
}
