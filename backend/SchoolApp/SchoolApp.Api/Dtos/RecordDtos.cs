using System.ComponentModel.DataAnnotations;

namespace SchoolApp.Api.Dtos;

// Sent by a Teacher. No RecordId (DB generates it), no CreatedBy (taken from the JWT).
public class RecordRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "StudentId is required.")]
    public int StudentId { get; set; }

    [Required, StringLength(100, MinimumLength = 1)]
    public string Subject { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "100", ErrorMessage = "Marks must be between 0 and 100.")]
    public decimal Marks { get; set; }

    [Required]
    public DateTime? ExamDate { get; set; }
}

// Returned by the API. StudentName comes from a SQL JOIN.
public class RecordDto
{
    public int RecordId { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public decimal Marks { get; set; }
    public DateTime ExamDate { get; set; }
    public int CreatedBy { get; set; }
}
// Result of the disconnected (SqlDataAdapter + DataSet) per-subject summary.
public class SubjectSummaryDto
{
    public string Subject { get; set; } = string.Empty;
    public int RecordCount { get; set; }
    public decimal AverageMarks { get; set; }
    public decimal HighestMarks { get; set; }
}