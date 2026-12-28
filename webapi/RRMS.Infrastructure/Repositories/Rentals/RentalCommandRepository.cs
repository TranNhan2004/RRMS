using RRMS.Application.Interfaces.Repositories.Rentals;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Rentals;

public class RentalCommandRepository : GenericCommandRepository<Rental>, IRentalCommandRepository
{
    public RentalCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
