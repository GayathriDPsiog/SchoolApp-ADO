using System.Data;
using Microsoft.Data.SqlClient;
using SchoolApp.Api.Dtos;

namespace SchoolApp.Api.Data;

public class RecordRepository : IRecordRepository
{
    private readonly string _connectionString;

    // Same JOIN you ran in SSMS in Step 3: adds the student's name to each record
    private const string SelectSql = @"
        SELECT r.RecordId, r.StudentId, s.FullName AS StudentName,
               r.Subject, r.Marks, r.ExamDate, r.CreatedBy
        FROM dbo.StudentRecords r
        INNER JOIN dbo.Users s ON s.UserId = r.StudentId";

    public RecordRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("SchoolAppDb")
            ?? throw new InvalidOperationException("Connection string 'SchoolAppDb' is missing in appsettings.json.");
    }

    // READ (all)
    public async Task<IReadOnlyList<RecordDto>> GetAllAsync()
    {
        var records = new List<RecordDto>();

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(SelectSql + " ORDER BY r.ExamDate DESC, r.RecordId DESC;", conn);

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            records.Add(Map(reader));
        }
        return records;
    }

    // READ (one)
    public async Task<RecordDto?> GetByIdAsync(int recordId)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(SelectSql + " WHERE r.RecordId = @RecordId;", conn);
        cmd.Parameters.Add("@RecordId", SqlDbType.Int).Value = recordId;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? Map(reader) : null;
    }

    // CREATE
    public async Task<int> CreateAsync(RecordRequestDto dto, int createdByTeacherId)
    {
        const string sql = @"INSERT INTO dbo.StudentRecords (StudentId, Subject, Marks, ExamDate, CreatedBy)
                             OUTPUT INSERTED.RecordId
                             VALUES (@StudentId, @Subject, @Marks, @ExamDate, @CreatedBy);";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        AddRecordParameters(cmd, dto);
        cmd.Parameters.Add("@CreatedBy", SqlDbType.Int).Value = createdByTeacherId;

        try
        {
            await conn.OpenAsync();
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }
        catch (SqlException ex)
        {
            throw SqlErrorTranslator.Translate(ex);
        }
    }

    // UPDATE
    public async Task<bool> UpdateAsync(int recordId, RecordRequestDto dto)
    {
        const string sql = @"UPDATE dbo.StudentRecords
                             SET StudentId = @StudentId, Subject = @Subject, Marks = @Marks, ExamDate = @ExamDate
                             WHERE RecordId = @RecordId;";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        AddRecordParameters(cmd, dto);
        cmd.Parameters.Add("@RecordId", SqlDbType.Int).Value = recordId;

        try
        {
            await conn.OpenAsync();
            return await cmd.ExecuteNonQueryAsync() > 0;   // ExecuteNonQuery = rows affected; 0 = id not found
        }
        catch (SqlException ex)
        {
            throw SqlErrorTranslator.Translate(ex);
        }
    }

    // DELETE
    public async Task<bool> DeleteAsync(int recordId)
    {
        const string sql = "DELETE FROM dbo.StudentRecords WHERE RecordId = @RecordId;";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@RecordId", SqlDbType.Int).Value = recordId;

        await conn.OpenAsync();
        return await cmd.ExecuteNonQueryAsync() > 0;
    }
    // DISCONNECTED access: SqlDataAdapter fills a DataSet in memory and closes the
    // connection. The summary is then calculated on the in-memory DataTable.
    // (SqlDataAdapter.Fill has no async version, so this method is synchronous.)
    public IReadOnlyList<SubjectSummaryDto> GetSubjectSummary()
    {
        var dataSet = new DataSet("SchoolReport");

        using (var conn = new SqlConnection(_connectionString))
        using (var cmd = new SqlCommand(SelectSql + ";", conn))
        using (var adapter = new SqlDataAdapter(cmd))
        {
            // Fill opens the connection, copies the rows into the DataSet, then closes it.
            adapter.Fill(dataSet, "StudentRecords");
        }   // connection is already closed here - everything below is in memory

        var table = dataSet.Tables["StudentRecords"]!;

        return table.AsEnumerable()
            .GroupBy(row => row.Field<string>("Subject")!)
            .Select(group => new SubjectSummaryDto
            {
                Subject = group.Key,
                RecordCount = group.Count(),
                AverageMarks = Math.Round(group.Average(row => row.Field<decimal>("Marks")), 2),
                HighestMarks = group.Max(row => row.Field<decimal>("Marks"))
            })
            .OrderBy(summary => summary.Subject)
            .ToList();
    }
    // Explicit SqlDbType + size (instead of AddWithValue) so parameters match the table columns exactly
    private static void AddRecordParameters(SqlCommand cmd, RecordRequestDto dto)
    {
        cmd.Parameters.Add("@StudentId", SqlDbType.Int).Value = dto.StudentId;
        cmd.Parameters.Add("@Subject", SqlDbType.NVarChar, 100).Value = dto.Subject.Trim();

        var marks = cmd.Parameters.Add("@Marks", SqlDbType.Decimal);
        marks.Precision = 5;   // DECIMAL(5,2)
        marks.Scale = 2;
        marks.Value = dto.Marks;

        cmd.Parameters.Add("@ExamDate", SqlDbType.Date).Value = dto.ExamDate!.Value.Date;
    }

    // Copies one SqlDataReader row into a RecordDto (manual mapping = ADO.NET)
    private static RecordDto Map(SqlDataReader reader) => new()
    {
        RecordId = reader.GetInt32(reader.GetOrdinal("RecordId")),
        StudentId = reader.GetInt32(reader.GetOrdinal("StudentId")),
        StudentName = reader.GetString(reader.GetOrdinal("StudentName")),
        Subject = reader.GetString(reader.GetOrdinal("Subject")),
        Marks = reader.GetDecimal(reader.GetOrdinal("Marks")),
        ExamDate = reader.GetDateTime(reader.GetOrdinal("ExamDate")),
        CreatedBy = reader.GetInt32(reader.GetOrdinal("CreatedBy"))
    };
}