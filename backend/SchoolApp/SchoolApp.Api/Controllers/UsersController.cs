using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolApp.Api.Data;
using SchoolApp.Api.Models;

namespace SchoolApp.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = AppRoles.Teacher)]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _users;

    public UsersController(IUserRepository users) => _users = users;

    // GET api/users/students
    [HttpGet("students")]
    public async Task<IActionResult> GetStudents() => Ok(await _users.GetStudentsAsync());
}