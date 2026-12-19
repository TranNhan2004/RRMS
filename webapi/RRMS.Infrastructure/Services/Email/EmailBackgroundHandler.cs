using MimeKit;
using RRMS.Application.Exceptions.Background;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Interfaces.Services.Email;
using RRMS.Application.Models.Email;

namespace RRMS.Infrastructure.Services.Email;

internal sealed class EmailBackgroundHandler : IBackgroundHandler<EmailMessageModel>
{
    private readonly IEmailSenderService _emailSenderService;

    public EmailBackgroundHandler(IEmailSenderService emailSenderService)
    {
        _emailSenderService = emailSenderService;
    }

    public Task HandleAsync(EmailMessageModel job, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(job.Recipient) || job.Recipient.Contains('\r') || job.Recipient.Contains('\n')
            || !MailboxAddress.TryParse(job.Recipient, out var recipient) || !recipient.Address.Contains('@')
            || string.IsNullOrWhiteSpace(job.Subject) || job.Subject.Contains('\r') || job.Subject.Contains('\n')
            || string.IsNullOrWhiteSpace(job.HtmlBody))
        {
            throw new NonRetryableBackgroundException("Invalid email message.");
        }

        return _emailSenderService.SendAsync(job, cancellationToken);
    }
}
