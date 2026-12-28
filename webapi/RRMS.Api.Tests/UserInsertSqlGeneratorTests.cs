using System.Text;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Services.Authentication;
using Xunit;

namespace RRMS.Api.Tests;

public class UserInsertSqlGeneratorTests
{
    [Fact]
    public void Generate_ShouldEncodeUserValuesAndUsePostgresSyntax_WhenValuesContainSqlCharacters()
    {
        // Arrange
        var passwordService = new Mock<IPasswordService>();
        passwordService.Setup(service => service.Hash("password")).Returns("hash'\\value");
        var generator = new UserInsertSqlGenerator(passwordService.Object);
        var encodedUserName = Convert.ToHexString(Encoding.UTF8.GetBytes("O'Brien\\name"));
        var encodedHash = Convert.ToHexString(Encoding.UTF8.GetBytes("hash'\\value"));

        // Act
        var sql = generator.Generate("O'Brien\\name", "USER@example.com", "password");

        // Assert
        sql.Should().Contain("INSERT INTO users");
        sql.Should().Contain($"decode('{encodedUserName}', 'hex')");
        sql.Should().Contain($"decode('{encodedHash}', 'hex')");
        sql.Should().NotContain("O'Brien");
        sql.Should().NotContain("is_deleted");
        sql.Should().Contain("SELECT uuidv7()");
        sql.Should().NotContain("gen_random_uuid()");
        sql.Should().Contain("FROM roles;");
        sql.Should().NotContain("WHERE code");
        sql.Should().EndWith("COMMIT;");
    }

    [Fact]
    public void Generate_ShouldRejectInvalidEmail_WhenEmailIsMalformed()
    {
        // Arrange
        var generator = new UserInsertSqlGenerator(Mock.Of<IPasswordService>());

        // Act
        var act = () => generator.Generate("admin", "invalid", "password");

        // Assert
        act.Should().Throw<ArgumentException>();
    }
}
