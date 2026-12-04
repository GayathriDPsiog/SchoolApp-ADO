using SchoolApp.Api.Dtos;
using SchoolApp.Api.Models;

namespace SchoolApp.Api.Data;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<int> CreateAsync(User user);
    Task<bool> IsStudentAsync(int userId);
    Task<IReadOnlyList<StudentSummaryDto>> GetStudentsAsync();
}

public interface IRecordRepository
{
    Task<IReadOnlyList<RecordDto>> GetAllAsync();
    Task<RecordDto?> GetByIdAsync(int recordId);
    Task<int> CreateAsync(RecordRequestDto dto, int createdByTeacherId);
    Task<bool> UpdateAsync(int recordId, RecordRequestDto dto);
    Task<bool> DeleteAsync(int recordId);
    IReadOnlyList<SubjectSummaryDto> GetSubjectSummary();
}