using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolApp.Api.Controllers;
using SchoolApp.Api.Data;
using SchoolApp.Api.Dtos;

namespace SchoolApp.Api.Tests;

// Tests for the SqlDataAdapter + DataSet summary endpoint.
// The repository is mocked, so no database is used.
public class SubjectSummaryTests
{
    private readonly Mock<IRecordRepository> _records = new();
    private readonly Mock<IUserRepository> _users = new();

    private RecordsController CreateController() => new(_records.Object, _users.Object);

    [Fact]
    public void GetSubjectSummary_ReturnsOk_WithSummaries()
    {
        // Arrange
        var summaries = new List<SubjectSummaryDto>
        {
            new() { Subject = "Mathematics", RecordCount = 2, AverageMarks = 85.50m, HighestMarks = 91m },
            new() { Subject = "Physics", RecordCount = 1, AverageMarks = 75m, HighestMarks = 75m }
        };
        _records.Setup(r => r.GetSubjectSummary()).Returns(summaries);

        // Act
        var result = CreateController().GetSubjectSummary();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsAssignableFrom<IReadOnlyList<SubjectSummaryDto>>(ok.Value);
        Assert.Equal(2, body.Count);
        Assert.Equal("Mathematics", body[0].Subject);
        Assert.Equal(85.50m, body[0].AverageMarks);
        _records.Verify(r => r.GetSubjectSummary(), Times.Once);
    }

    [Fact]
    public void GetSubjectSummary_ReturnsOk_WithEmptyList_WhenNoRecordsExist()
    {
        // Arrange (edge case: empty table)
        _records.Setup(r => r.GetSubjectSummary()).Returns(new List<SubjectSummaryDto>());

        // Act
        var result = CreateController().GetSubjectSummary();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsAssignableFrom<IReadOnlyList<SubjectSummaryDto>>(ok.Value);
        Assert.Empty(body);
    }

    [Fact]
    public void GetSubjectSummary_WhenDataLayerFails_ExceptionPropagates()
    {
        // Arrange (exception case: the database call fails)
        _records.Setup(r => r.GetSubjectSummary())
                .Throws(new InvalidOperationException("simulated database failure"));

        // Act + Assert (not swallowed; the exception handler turns it into a 500)
        Assert.Throws<InvalidOperationException>(() => CreateController().GetSubjectSummary());
    }

    [Fact]
    public void GetSubjectSummary_AllowsStudentsAndTeachers()
    {
        // [Authorize] is enforced by middleware, which does not run in a unit test,
        // so we check the attribute itself.
        var roles = typeof(RecordsController)
            .GetMethod(nameof(RecordsController.GetSubjectSummary))!
            .GetCustomAttribute<AuthorizeAttribute>()?.Roles;

        Assert.Contains("Student", roles);
        Assert.Contains("Teacher", roles);
    }
}