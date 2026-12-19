using RRMS.Application.Interfaces.Repositories.EmailTemplates;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.EmailTemplates;

public class EmailTemplateCommandRepository : GenericCommandRepository<EmailTemplate>, IEmailTemplateCommandRepository
{
    public EmailTemplateCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
