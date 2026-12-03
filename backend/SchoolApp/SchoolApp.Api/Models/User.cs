namespace SchoolApp.Api.Models;

// MODEL: mirrors one row of dbo.Users.
// In ADO.NET nothing fills this automatically. In Step 6 the repository
// copies each column from SqlDataReader into these properties by hand.
public class User
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Role { get; set; } = string.Empty;          // "Student" or "Teacher"
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;  // never the plain password
}