using RRMS.Application.Interfaces.Services.Background;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Models.Email;
using RRMS.Infrastructure.Services.Authentication;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Email;

public class AuthenticationEmailServiceTests
{
    [Fact]
    public async Task SendVerificationAsync_ShouldQueueEncodedHtml_WhenConfigurationIsValid()
    {
        // Arrange
        var queue = new Mock<IBackgroundQueue<EmailMessageModel>>();
        EmailMessageModel? email = null;
        queue.Setup(x => x.EnqueueAsync(It.IsAny<EmailMessageModel>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessageModel, CancellationToken>((value, _) => email = value).ReturnsAsync(Guid.NewGuid());
        var service = new AuthenticationEmailService(queue.Object);

        // Act
        await service.SendVerificationAsync("user@example.org", "https://example.org/?a=1&b=2\" onclick=\"bad");

        // Assert
        email.Should().NotBeNull();
        email!.Subject.Should().Be("Verify your email");
        email.HtmlBody.Should().Contain("&amp;").And.Contain("&quot;").And.NotContain("\" onclick=\"");
    }

    [Fact]
    public async Task SendVerificationAsync_ShouldPropagateFailure_WhenQueueRejectsMessage()
    {
        // Arrange
        var queue = new Mock<IBackgroundQueue<EmailMessageModel>>();
        queue.Setup(x => x.EnqueueAsync(It.IsAny<EmailMessageModel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());
        var service = new AuthenticationEmailService(queue.Object);

        // Act
        var action = () => service.SendVerificationAsync("user@example.org", "https://example.org/verify");

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
