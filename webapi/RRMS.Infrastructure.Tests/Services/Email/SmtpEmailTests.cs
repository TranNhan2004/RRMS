using AwesomeAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Infrastructure.Services.Background;
using MimeKit;
using Moq;
using RRMS.Application.Models.Email;
using RRMS.Application.Interfaces.Services.Email;
using RRMS.Infrastructure.Options;
using RRMS.Infrastructure.Services.Email;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Email;

public class SmtpEmailTests
{
    [Fact]
    public void CreateMessage_ShouldSetHtmlBody_WhenEmailIsPrepared()
    {
        // Arrange
        var sender = new SmtpEmailSender(Microsoft.Extensions.Options.Options.Create(new EmailOptions
        {
            DefaultFromEmail = "sender@example.org",
            DefaultFromName = "Rentals"
        }), new Mock<IHostEnvironment>().Object);

        // Act
        var message = sender.CreateMessage(new EmailMessageModel
        {
            Recipient = "user@example.org",
            Subject = "Verify",
            HtmlBody = "<p>Hello</p>"
        });

        // Assert
        message.Subject.Should().Be("Verify");
        message.From.Mailboxes.Single().Address.Should().Be("sender@example.org");
        message.Body.Should().BeOfType<TextPart>().Which.IsHtml.Should().BeTrue();
        message.HtmlBody.Should().Be("<p>Hello</p>");
    }

    [Fact]
    public async Task ExecuteAsync_ShouldContinueProcessing_WhenSendingAnEmailFails()
    {
        // Arrange
        var options = Microsoft.Extensions.Options.Options.Create(new BackgroundOptions<EmailMessageModel>
        {
            Capacity = 2,
            MaxRetries = 0
        });
        var queue = new BackgroundQueue<EmailMessageModel>(options);
        var sender = new Mock<IEmailSenderService>();
        var completed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        sender.SetupSequence(x => x.SendAsync(It.IsAny<EmailMessageModel>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("private"))
            .Returns(() => { completed.SetResult(); return Task.CompletedTask; });
        using var provider = new ServiceCollection()
            .AddScoped<IBackgroundHandler<EmailMessageModel>>(_ => new EmailBackgroundHandler(sender.Object))
            .BuildServiceProvider();
        using var service = new BackgroundWorker<EmailMessageModel>(queue, options, provider.GetRequiredService<IServiceScopeFactory>(),
            Mock.Of<IBackgroundRetryScheduler>(), Serilog.Log.Logger);
        var message = new EmailMessageModel
        {
            Recipient = "user@example.org",
            Subject = "Subject",
            HtmlBody = "<p>Body</p>"
        };
        await queue.EnqueueAsync(message);
        await queue.EnqueueAsync(message);

        // Act
        await service.StartAsync(CancellationToken.None);
        await completed.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        // Assert
        sender.Verify(x => x.SendAsync(message, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
