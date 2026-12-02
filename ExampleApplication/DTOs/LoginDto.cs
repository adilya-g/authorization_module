using System.ComponentModel.DataAnnotations;

namespace ExampleApplication.DTO;

public class LoginDto
{
    [Required]
    [StringLength(254, MinimumLength = 3)]
    [EmailAddress]
    public string email { get; set; } = string.Empty;
    [Required]
    [StringLength(255, MinimumLength = 6)]
    public string password { get; set; } = string.Empty;
}