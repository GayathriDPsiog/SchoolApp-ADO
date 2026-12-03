using System.ComponentModel.DataAnnotations;

namespace SchoolApp.Api.Dtos;

// Requirement §9: Name, DOB, Designation, Email, Password
public class RegisterDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    public DateTime? DateOfBirth { get; set; }   // nullable so a MISSING date is caught by [Required]

    [Required, RegularExpression("^(Student|Teacher)$", ErrorMessage = "Designation must be Student or Teacher.")]
    public string Designation { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

// Returned after login. No PasswordHash, ever.
public record AuthResponseDto(string Token, int UserId, string FullName, string Role);

// For the Teacher's "select student" dropdown
public record StudentSummaryDto(int UserId, string FullName, string Email);