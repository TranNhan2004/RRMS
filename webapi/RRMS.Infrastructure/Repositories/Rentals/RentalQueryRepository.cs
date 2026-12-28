using RRMS.Application.Interfaces.Repositories.Rentals;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Rentals;

public class RentalQueryRepository : GenericQueryRepository<Rental>, IRentalQueryRepository
{
    public RentalQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }
}
