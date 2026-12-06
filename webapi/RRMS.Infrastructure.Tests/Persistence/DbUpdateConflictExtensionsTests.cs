using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using RRMS.Infrastructure.Persistence.Extensions;
using Xunit;

namespace RRMS.Infrastructure.Tests.Persistence;

public class DbUpdateConflictExtensionsTests
{
    [Theory]
    [InlineData(PostgresErrorCodes.UniqueViolation, true)]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation, false)]
    public void IsUniqueConstraintViolation_ShouldMatchUniqueViolation_WhenPostgresReportsAnError(string sqlState, bool expected)
    {
        // Arrange
        var postgresException = new PostgresException("error", "ERROR", "ERROR", sqlState);
        var exception = new DbUpdateException("update failed", postgresException);

        // Act
        var result = exception.IsUniqueConstraintViolation();

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void IsUniqueConstraintViolation_ShouldReturnFalse_WhenExceptionIsNotPostgres()
    {
        // Arrange
        var exception = new DbUpdateException("update failed", new InvalidOperationException());

        // Act
        var result = exception.IsUniqueConstraintViolation();

        // Assert
        result.Should().BeFalse();
    }
}
