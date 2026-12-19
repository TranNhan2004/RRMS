using RRMS.Application.Interfaces.Services.Background;
using System.Text.Encodings.Web;
using RRMS.Application.Interfaces.Services.Authentication;
using RRMS.Application.Models.Email;

namespace RRMS.Infrastructure.Services.Authentication;

/// <summary>
/// Builds and queues the verification email sent during registration.
/// </summary>
public class AuthenticationEmailService : IAuthenticationEmailService
{
    private readonly IBackgroundQueue<EmailMessageModel> _queue;

    public AuthenticationEmailService(IBackgroundQueue<EmailMessageModel> queue)
    {
        _queue = queue;
    }

    public async Task SendVerificationAsync(string recipient, string verificationLink, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var encodedLink = HtmlEncoder.Default.Encode(verificationLink);
        var email = new EmailMessageModel
        {
            Recipient = recipient,
            Subject = "Verify your email",
            HtmlBody = $"<p>Open this link to verify your email:</p><p><a href=\"{encodedLink}\">Verify your email</a></p>"
        };
        await _queue.EnqueueAsync(email, cancellationToken);
    }
}
