using AwesomeAssertions;
using Moq;
using RRMS.Application.Exceptions.Background;
using RRMS.Application.Interfaces.Services.Email;
using RRMS.Application.Models.Email;
using RRMS.Infrastructure.Services.Email;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Email;

public class EmailQueueServiceTests
{
    [Theory]
    [InlineData("invalid", "Subject", "<p>Text</p>")]
    [InlineData("user@example.org", "Subject\r\nBcc: evil@example.org", "<p>Text</p>")]
    [InlineData("user@example.org", "Subject", "")]
    public async Task HandleAsync_ShouldRejectInvalidMessage_WhenFieldsAreInvalid(string recipient, string subject, string body)
    {
        // Arrange
        var handler = new EmailBackgroundHandler(Mock.Of<IEmailSenderService>());
        var message = new EmailMessageModel
        {
            Recipient = recipient,
            Subject = subject,
            HtmlBody = body
        };

        // Act
        var action = () => handler.HandleAsync(message, CancellationToken.None);

        // Assert
        await action.Should().ThrowAsync<NonRetryableBackgroundException>();
    }
}
