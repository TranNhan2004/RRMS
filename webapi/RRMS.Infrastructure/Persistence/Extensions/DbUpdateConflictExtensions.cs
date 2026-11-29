using Microsoft.EntityFrameworkCore;
using Npgsql;
using RRMS.Domain.Exceptions;

namespace RRMS.Infrastructure.Persistence.Extensions;

public static class DbUpdateConflictExtensions
{
    public static bool IsUniqueConstraintViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    public static ConflictException ToConflictException(this DbUpdateException exception, DbContext context) =>
        new("Duplicate value for unique constraint.");
}
