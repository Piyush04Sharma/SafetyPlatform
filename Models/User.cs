using System.ComponentModel.DataAnnotations;

namespace SafetyPlatform.Models;

public class User
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = "";

    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";

    [StringLength(30)]
    public string Role { get; set; } = Roles.Employee;
}
