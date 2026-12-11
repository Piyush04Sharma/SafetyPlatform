using System.ComponentModel.DataAnnotations;

namespace SafetyPlatform.Models;

public class Department
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Department name is required"), StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(150)]
    public string? Location { get; set; }

    public ICollection<Worker> Workers { get; set; } = new List<Worker>();
}
