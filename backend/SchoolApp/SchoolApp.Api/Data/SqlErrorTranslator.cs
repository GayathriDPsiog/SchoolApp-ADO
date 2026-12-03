using Microsoft.Data.SqlClient;
using SchoolApp.Api.Exceptions;

namespace SchoolApp.Api.Data;

//   2627 / 2601 = UNIQUE violation (duplicate email)
//   547         = FOREIGN KEY or CHECK violation
// Anything else is re-thrown unchanged -> becomes a 500 error.
internal static class SqlErrorTranslator
{
    public static Exception Translate(SqlException ex) => ex.Number switch
    {
        2627 or 2601 => new DataConflictException("A record with the same unique value already exists.", ex),
        547 => new DataConflictException("The data violates a database rule (invalid reference or value out of range).", ex),
        _ => ex
    };
}