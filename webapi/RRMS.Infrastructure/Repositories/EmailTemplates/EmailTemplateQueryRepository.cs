using RRMS.Application.Interfaces.Repositories.EmailTemplates;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.EmailTemplates;

public class EmailTemplateQueryRepository : GenericQueryRepository<EmailTemplate>, IEmailTemplateQueryRepository
{
    public EmailTemplateQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext appDbContext)
        : base(logger, appDbContext)
    {
    }
}
