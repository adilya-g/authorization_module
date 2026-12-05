using System.ComponentModel.DataAnnotations;

namespace ExampleApplication.DTO;

public class UserDto
{
    [Required]
    public string UserId { get; set; } = string.Empty;
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string FirstName { get; set; } = string.Empty;
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string LastName { get; set; } = string.Empty;
    [Required]
    [StringLength(254, MinimumLength = 3)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
