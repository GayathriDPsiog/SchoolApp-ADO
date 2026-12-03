using System.Data;
using Microsoft.Data.SqlClient;
using SchoolApp.Api.Dtos;
using SchoolApp.Api.Exceptions;
using SchoolApp.Api.Models;

namespace SchoolApp.Api.Data;

public class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    // IConfiguration = appsettings.json, injected by ASP.NET Core (§3 "injected via configuration")
    public UserRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SchoolAppDb")
            ?? throw new InvalidOperationException("Connection string 'SchoolAppDb' is missing in appsettings.json.");
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        const string sql = @"SELECT UserId, FullName, DateOfBirth, Role, Email, PasswordHash
                             FROM dbo.Users WHERE Email = @Email;";

        await using var conn = new SqlConnection(_connectionString);   // 1. connection
        await using var cmd = new SqlCommand(sql, conn);                // 2. command
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = email;  // 3. parameter (blocks SQL injection)

        await conn.OpenAsync();                                         // 4. open
        await using var reader = await cmd.ExecuteReaderAsync();        // 5. execute (forward-only reader)

        if (!await reader.ReadAsync()) return null;                     // no row = no such user

        // 6. copy columns into the Model BY HAND (this is what an ORM would automate)
        return new User
        {
            UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
            FullName = reader.GetString(reader.GetOrdinal("FullName")),
            DateOfBirth = reader.GetDateTime(reader.GetOrdinal("DateOfBirth")),
            Role = reader.GetString(reader.GetOrdinal("Role")),
            Email = reader.GetString(reader.GetOrdinal("Email")),
            PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash"))
        };
    }   // 7. 'await using' closes the connection -> returned to the connection pool

    public async Task<int> CreateAsync(User user)
    {
        // OUTPUT INSERTED.UserId returns the IDENTITY value SQL Server generated
        const string sql = @"INSERT INTO dbo.Users (FullName, DateOfBirth, Role, Email, PasswordHash)
                             OUTPUT INSERTED.UserId
                             VALUES (@FullName, @DateOfBirth, @Role, @Email, @PasswordHash);";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = user.FullName;
        cmd.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = user.DateOfBirth.Date;
        cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 10).Value = user.Role;
        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 256).Value = user.Email;
        cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 500).Value = user.PasswordHash;

        try
        {
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());    // ExecuteScalar = ONE value back
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            throw new DataConflictException("Email is already registered.", ex);
        }
        catch (SqlException ex)
        {
            throw SqlErrorTranslator.Translate(ex);
        }
    }

    public async Task<bool> IsStudentAsync(int userId)
    {
        const string sql = "SELECT COUNT(1) FROM dbo.Users WHERE UserId = @UserId AND Role = @Role;";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
        cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 10).Value = AppRoles.Student;

        await conn.OpenAsync();
        return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
    }

    public async Task<IReadOnlyList<StudentSummaryDto>> GetStudentsAsync()
    {
        const string sql = @"SELECT UserId, FullName, Email FROM dbo.Users
                             WHERE Role = @Role ORDER BY FullName;";

        var students = new List<StudentSummaryDto>();

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 10).Value = AppRoles.Student;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())                                 // loop = one row at a time
        {
            students.Add(new StudentSummaryDto(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));
        }
        return students;
    }
}