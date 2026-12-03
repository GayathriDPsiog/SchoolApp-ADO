using System.ComponentModel.DataAnnotations;
using SchoolApp.Api.Dtos;

namespace SchoolApp.Api.Tests;

// In the running API, [ApiController] applies these rules and returns 400.
// Here we run the same rules directly.
public class DtoValidationTests
{
    private static List<ValidationResult> Validate(object dto)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100.01)]
    [InlineData(150)]
    public void Record_MarksOutOfRange_IsInvalid(double marks)
    {
        var dto = new RecordRequestDto { StudentId = 1, Subject = "Maths", Marks = (decimal)marks, ExamDate = DateTime.Today };
        Assert.Contains(Validate(dto), r => r.MemberNames.Contains(nameof(RecordRequestDto.Marks)));
    }

    [Fact]
    public void Record_MissingSubjectAndNullDate_IsInvalid()
    {
        var dto = new RecordRequestDto { StudentId = 1, Subject = "", Marks = 50, ExamDate = null };
        var errors = Validate(dto);
        Assert.Contains(errors, r => r.MemberNames.Contains(nameof(RecordRequestDto.Subject)));
        Assert.Contains(errors, r => r.MemberNames.Contains(nameof(RecordRequestDto.ExamDate)));
    }

    [Fact]
    public void Record_ValidInput_HasNoErrors()
    {
        var dto = new RecordRequestDto { StudentId = 1, Subject = "Maths", Marks = 100, ExamDate = DateTime.Today };
        Assert.Empty(Validate(dto));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("teacher")]   // case-sensitive
    [InlineData("")]
    public void Register_InvalidDesignation_IsInvalid(string designation)
    {
        var dto = new RegisterDto
        {
            FullName = "Asha",
            DateOfBirth = new DateTime(2004, 1, 1),
            Designation = designation,
            Email = "a@test.com",
            Password = "Password1"
        };
        Assert.Contains(Validate(dto), r => r.MemberNames.Contains(nameof(RegisterDto.Designation)));
    }
}