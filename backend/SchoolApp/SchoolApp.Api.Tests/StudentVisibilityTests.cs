using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolApp.Api.Controllers;
using SchoolApp.Api.Data;
using SchoolApp.Api.Dtos;

namespace SchoolApp.Api.Tests;

public class StudentVisibilityTests
{
    private readonly Mock<IRecordRepository> _records = new();
    private readonly Mock<IUserRepository> _users = new();

    private RecordsController CreateController(int userId, string role) =>
        new(_records.Object, _users.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        new[] { new Claim("sub", userId.ToString()), new Claim("role", role) }, "Test"))
                }
            }
        };

    private static List<RecordDto> TwoStudentsData() => new()
    {
        new() { RecordId = 1, StudentId = 2, StudentName = "Student A", Subject = "Maths", Marks = 80 },
        new() { RecordId = 2, StudentId = 3, StudentName = "Student B", Subject = "Physics", Marks = 70 }
    };

    [Fact]
    public async Task GetAll_AsStudent_ReturnsOnlyOwnRecords()
    {
        // Arrange
        _records.Setup(r => r.GetAllAsync()).ReturnsAsync(TwoStudentsData());

        // Act
        var result = await CreateController(2, "Student").GetAll();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsAssignableFrom<IEnumerable<RecordDto>>(ok.Value);
        Assert.Equal(2, Assert.Single(body).StudentId);
    }

    [Fact]
    public async Task GetAll_AsTeacher_ReturnsAllRecords()
    {
        _records.Setup(r => r.GetAllAsync()).ReturnsAsync(TwoStudentsData());

        var result = await CreateController(1, "Teacher").GetAll();

        var body = Assert.IsAssignableFrom<IEnumerable<RecordDto>>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(2, body.Count());
    }

    [Fact]
    public async Task GetById_AsStudent_ForAnotherStudentsRecord_Returns404()
    {
        _records.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(TwoStudentsData()[1]);   // belongs to student 3

        var result = await CreateController(2, "Student").GetById(2);

        Assert.IsType<NotFoundResult>(result);
    }
}