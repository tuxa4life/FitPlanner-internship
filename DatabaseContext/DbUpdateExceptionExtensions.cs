using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.DatabaseContext
{
    public static class DbUpdateExceptionExtensions
    {
        private const int DuplicateKeyInIndex = 2601;
        private const int UniqueConstraintViolation = 2627;

        public static bool IsUniqueViolation(this DbUpdateException exception) =>
            exception.InnerException is SqlException { Number: DuplicateKeyInIndex or UniqueConstraintViolation };
    }
}
