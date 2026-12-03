using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolApp.Api.Data;
using SchoolApp.Api.Dtos;
using SchoolApp.Api.Exceptions;
using SchoolApp.Api.Models;
using SchoolApp.Api.Services;

namespace SchoolApp.Api.Controllers;

[ApiController]               // auto-validates DTOs -> 400 on bad input
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ITokenService _tokens;

    // Dependency Injection: ASP.NET Core passes these in (registered in Program.cs)
    public AuthController(IUserRepository users, IPasswordHasher<User> hasher, ITokenService tokens)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
    }

    // POST api/auth/register
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        if (dto.DateOfBirth!.Value.Date >= DateTime.Today)
            return BadRequest(new { message = "Date of birth must be in the past." });

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            DateOfBirth = dto.DateOfBirth.Value.Date,
            Role = dto.Designation,
            Email = dto.Email.Trim().ToLowerInvariant()   // "A@x.com" and "a@x.com" = same login
        };

        // PBKDF2 + random salt. Only the HASH is stored, never the password (§8).
        user.PasswordHash = _hasher.HashPassword(user, dto.Password);

        try
        {
            user.UserId = await _users.CreateAsync(user);   // -> ADO.NET INSERT
        }
        catch (DataConflictException)
        {
            return Conflict(new { message = "Email is already registered." });   // 409
        }

        return StatusCode(StatusCodes.Status201Created,
            new { user.UserId, user.FullName, user.Email, user.Role });
    }

    // POST api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var user = await _users.GetByEmailAsync(dto.Email.Trim().ToLowerInvariant());   // -> ADO.NET SELECT

        // Same message for "unknown email" and "wrong password", so attackers
        // can't find out which emails are registered.
        if (user is null)
            return Unauthorized(new { message = "Invalid email or password." });

        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (result == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid email or password." });

        var token = _tokens.CreateToken(user);
        return Ok(new AuthResponseDto(token, user.UserId, user.FullName, user.Role));
    }
}