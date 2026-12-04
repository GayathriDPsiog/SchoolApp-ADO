using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolApp.Api.Data;
using SchoolApp.Api.Dtos;
using SchoolApp.Api.Exceptions;
using SchoolApp.Api.Models;

namespace SchoolApp.Api.Controllers;

[ApiController]
[Route("api/records")]
[Authorize]   // every endpoint needs a valid JWT -> 401 without one
public class RecordsController : ControllerBase
{
    private readonly IRecordRepository _records;
    private readonly IUserRepository _users;

    public RecordsController(IRecordRepository records, IUserRepository users)
    {
        _records = records;
        _users = users;
    }

    // READ - Students and Teachers (§10)
    [HttpGet]
    [Authorize(Roles = AppRoles.Student + "," + AppRoles.Teacher)]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _records.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = AppRoles.Student + "," + AppRoles.Teacher)]
    public async Task<IActionResult> GetById(int id)
    {
        var record = await _records.GetByIdAsync(id);
        return record is null ? NotFound() : Ok(record);
    }
    // DISCONNECTED report (SqlDataAdapter + DataSet) - Students and Teachers
    [HttpGet("summary")]
    [Authorize(Roles = AppRoles.Student + "," + AppRoles.Teacher)]
    public IActionResult GetSubjectSummary()
    {
        return Ok(_records.GetSubjectSummary());
    }
    // CREATE - Teachers only (a Student gets 403 Forbidden)
    [HttpPost]
    [Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> Create(RecordRequestDto dto)
    {
        // Business rule the foreign key can't enforce: StudentId must be a *Student*
        if (!await _users.IsStudentAsync(dto.StudentId))
            return BadRequest(new { message = "StudentId must belong to a registered student." });

        var teacherId = GetCurrentUserId();     // from the JWT, so it can't be faked
        if (teacherId is null) return Unauthorized();

        int newId;
        try
        {
            newId = await _records.CreateAsync(dto, teacherId.Value);
        }
        catch (DataConflictException ex)
        {
            return Conflict(new { message = ex.Message });   // 409
        }

        var created = await _records.GetByIdAsync(newId);
        return CreatedAtAction(nameof(GetById), new { id = newId }, created);   // 201 + Location header
    }

    // UPDATE - Teachers only
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> Update(int id, RecordRequestDto dto)
    {
        if (!await _users.IsStudentAsync(dto.StudentId))
            return BadRequest(new { message = "StudentId must belong to a registered student." });

        try
        {
            var updated = await _records.UpdateAsync(id, dto);
            return updated ? NoContent() : NotFound();   // 204 or 404
        }
        catch (DataConflictException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // DELETE - Teachers only
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Teacher)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _records.DeleteAsync(id);
        return deleted ? NoContent() : NotFound();
    }

    // Reads the "sub" claim (user id) put in the token by TokenService
    private int? GetCurrentUserId()
    {
        var sub = User.FindFirst("sub")?.Value;
        return int.TryParse(sub, out var id) ? id : null;
    }
}