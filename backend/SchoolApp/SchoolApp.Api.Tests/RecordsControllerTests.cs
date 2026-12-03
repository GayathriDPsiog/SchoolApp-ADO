using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolApp.Api.Controllers;
using SchoolApp.Api.Data;
using SchoolApp.Api.Dtos;
using SchoolApp.Api.Exceptions;

namespace SchoolApp.Api.Tests;

public class RecordsControllerTests
{
    private const int TeacherId = 10;
    private const int StudentId = 2;

    // Moq fakes: no database involved
    private readonly Mock<IRecordRepository> _records = new();
    private readonly Mock<IUserRepository> _users = new();

    // Builds the controller with a fake logged-in teacher (the "sub" claim the JWT would carry)
    private RecordsController CreateController(int loggedInUserId = TeacherId)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("sub", loggedInUserId.ToString()), new Claim("role", "Teacher") },
            authenticationType: "Test"));

        return new RecordsController(_records.Object, _users.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
    }

    private static RecordRequestDto ValidRequest() => new()
    {
        StudentId = StudentId,
        Subject = "Mathematics",
        Marks = 87.5m,
        ExamDate = new DateTime(2026, 11, 15)
    };

    // ---------- READ ----------

    [Fact]
    public async Task GetAll_ReturnsOk_WithAllRecords()
    {
        // Arrange
        var data = new List<RecordDto>
        {
            new() { RecordId = 1, StudentId = StudentId, StudentName = "A", Subject = "Maths", Marks = 80 },
            new() { RecordId = 2, StudentId = StudentId, StudentName = "A", Subject = "Physics", Marks = 70 }
        };
        _records.Setup(r => r.GetAllAsync()).ReturnsAsync(data);

        // Act
        var result = await CreateController().GetAll();

        // Assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsAssignableFrom<IReadOnlyList<RecordDto>>(ok.Value);
        Assert.Equal(2, body.Count);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNotFound()
    {
        _records.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((RecordDto?)null);

        var result = await CreateController().GetById(999);

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- CREATE ----------

    [Fact]
    public async Task Create_ValidInput_ReturnsCreated_AndSavesLoggedInTeacherAsCreator()
    {
        var dto = ValidRequest();
        _users.Setup(u => u.IsStudentAsync(StudentId)).ReturnsAsync(true);
        _records.Setup(r => r.CreateAsync(dto, TeacherId)).ReturnsAsync(5);
        _records.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(new RecordDto { RecordId = 5, Subject = "Mathematics" });

        var result = await CreateController().Create(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(5, Assert.IsType<RecordDto>(created.Value).RecordId);
        _records.Verify(r => r.CreateAsync(dto, TeacherId), Times.Once);   // teacher id came from the token
    }

    [Fact]
    public async Task Create_StudentIdIsNotAStudent_ReturnsBadRequest_AndNeverInserts()
    {
        var dto = ValidRequest();
        dto.StudentId = TeacherId;   // edge case: record pointed at a teacher
        _users.Setup(u => u.IsStudentAsync(TeacherId)).ReturnsAsync(false);

        var result = await CreateController().Create(dto);

        Assert.IsType<BadRequestObjectResult>(result);
        _records.Verify(r => r.CreateAsync(It.IsAny<RecordRequestDto>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Create_DatabaseRuleViolated_ReturnsConflict()
    {
        var dto = ValidRequest();
        _users.Setup(u => u.IsStudentAsync(StudentId)).ReturnsAsync(true);
        _records.Setup(r => r.CreateAsync(dto, TeacherId))
                .ThrowsAsync(new DataConflictException("constraint violated"));

        var result = await CreateController().Create(dto);

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Create_UnexpectedDatabaseFailure_ExceptionIsNotSwallowed()
    {
        // Unknown failures (e.g. DB server down) must reach the global handler -> 500
        var dto = ValidRequest();
        _users.Setup(u => u.IsStudentAsync(StudentId)).ReturnsAsync(true);
        _records.Setup(r => r.CreateAsync(dto, TeacherId))
                .ThrowsAsync(new InvalidOperationException("connection failed"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateController().Create(dto));
    }

    // ---------- UPDATE ----------

    [Fact]
    public async Task Update_ExistingRecord_ReturnsNoContent()
    {
        var dto = ValidRequest();
        _users.Setup(u => u.IsStudentAsync(StudentId)).ReturnsAsync(true);
        _records.Setup(r => r.UpdateAsync(1, dto)).ReturnsAsync(true);

        var result = await CreateController().Update(1, dto);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Update_UnknownRecord_ReturnsNotFound()
    {
        var dto = ValidRequest();
        _users.Setup(u => u.IsStudentAsync(StudentId)).ReturnsAsync(true);
        _records.Setup(r => r.UpdateAsync(999, dto)).ReturnsAsync(false);

        var result = await CreateController().Update(999, dto);

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Delete_ExistingRecord_ReturnsNoContent()
    {
        _records.Setup(r => r.DeleteAsync(1)).ReturnsAsync(true);

        var result = await CreateController().Delete(1);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_UnknownRecord_ReturnsNotFound()
    {
        _records.Setup(r => r.DeleteAsync(999)).ReturnsAsync(false);

        var result = await CreateController().Delete(999);

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- ROLE-BASED ACCESS (§12) ----------
    // [Authorize] is enforced by middleware, which doesn't run in unit tests,
    // so we check the attributes are present and correct. (Real 403s were proven in Step 9.)

    [Theory]
    [InlineData(nameof(RecordsController.Create))]
    [InlineData(nameof(RecordsController.Update))]
    [InlineData(nameof(RecordsController.Delete))]
    public void WriteActions_AreRestrictedToTeachers(string actionName)
    {
        Assert.Equal("Teacher", GetRoles(actionName));
    }

    [Theory]
    [InlineData(nameof(RecordsController.GetAll))]
    [InlineData(nameof(RecordsController.GetById))]
    public void ReadActions_AllowStudentsAndTeachers(string actionName)
    {
        var roles = GetRoles(actionName);
        Assert.Contains("Student", roles);
        Assert.Contains("Teacher", roles);
    }

    [Fact]
    public void Controller_RequiresAuthentication()
    {
        Assert.NotNull(typeof(RecordsController).GetCustomAttribute<AuthorizeAttribute>());
    }

    private static string? GetRoles(string actionName) =>
        typeof(RecordsController).GetMethod(actionName)!
            .GetCustomAttribute<AuthorizeAttribute>()?.Roles;
}