using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolApp.Api.Controllers;
using SchoolApp.Api.Data;
using SchoolApp.Api.Dtos;
using SchoolApp.Api.Exceptions;
using SchoolApp.Api.Models;
using SchoolApp.Api.Services;

namespace SchoolApp.Api.Tests;

public class AuthControllerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly IPasswordHasher<User> _hasher = new PasswordHasher<User>();   // real: pure logic, no DB

    private AuthController CreateController() => new(_users.Object, _hasher, _tokens.Object);

    private static RegisterDto ValidRegistration() => new()
    {
        FullName = "Asha Kumar",
        DateOfBirth = new DateTime(2004, 5, 10),
        Designation = "Student",
        Email = "Asha@Test.com",
        Password = "Student@123"
    };

    [Fact]
    public async Task Register_Valid_ReturnsCreated_AndStoresHashNotPlainPassword()
    {
        User? saved = null;
        _users.Setup(u => u.CreateAsync(It.IsAny<User>()))
              .Callback<User>(u => saved = u)     // capture what would be saved
              .ReturnsAsync(1);

        var result = await CreateController().Register(ValidRegistration());

        var created = Assert.IsType<ObjectResult>(result);
        Assert.Equal(201, created.StatusCode);
        Assert.NotNull(saved);
        Assert.NotEqual("Student@123", saved!.PasswordHash);   // never plain text (§8)
        Assert.Equal("asha@test.com", saved.Email);             // email normalised
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        _users.Setup(u => u.CreateAsync(It.IsAny<User>()))
              .ThrowsAsync(new DataConflictException("duplicate"));

        var result = await CreateController().Register(ValidRegistration());

        Assert.IsType<ConflictObjectResult>(result);
    }

    [Fact]
    public async Task Register_DateOfBirthInFuture_ReturnsBadRequest()
    {
        var dto = ValidRegistration();
        dto.DateOfBirth = DateTime.Today.AddDays(1);

        var result = await CreateController().Register(dto);

        Assert.IsType<BadRequestObjectResult>(result);
        _users.Verify(u => u.CreateAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_CorrectPassword_ReturnsToken()
    {
        var user = new User { UserId = 1, FullName = "T", Email = "t@test.com", Role = "Teacher" };
        user.PasswordHash = _hasher.HashPassword(user, "Teacher@123");
        _users.Setup(u => u.GetByEmailAsync("t@test.com")).ReturnsAsync(user);
        _tokens.Setup(t => t.CreateToken(user)).Returns("fake-jwt");

        var result = await CreateController().Login(new LoginDto { Email = "t@test.com", Password = "Teacher@123" });

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<AuthResponseDto>(ok.Value);
        Assert.Equal("fake-jwt", body.Token);
        Assert.Equal("Teacher", body.Role);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        var user = new User { UserId = 1, Email = "t@test.com", Role = "Teacher" };
        user.PasswordHash = _hasher.HashPassword(user, "Teacher@123");
        _users.Setup(u => u.GetByEmailAsync("t@test.com")).ReturnsAsync(user);

        var result = await CreateController().Login(new LoginDto { Email = "t@test.com", Password = "wrong" });

        Assert.IsType<UnauthorizedObjectResult>(result);
        _tokens.Verify(t => t.CreateToken(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Login_UnknownEmail_ReturnsUnauthorized()
    {
        _users.Setup(u => u.GetByEmailAsync(It.IsAny<string>())).ReturnsAsync((User?)null);

        var result = await CreateController().Login(new LoginDto { Email = "nobody@test.com", Password = "x" });

        Assert.IsType<UnauthorizedObjectResult>(result);
    }
}