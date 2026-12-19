using RRMS.Application.Interfaces.Repositories.AddressLines;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.AddressLines;

public class AddressLineCommandRepository : GenericCommandRepository<AddressLine>, IAddressLineCommandRepository
{
    public AddressLineCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
