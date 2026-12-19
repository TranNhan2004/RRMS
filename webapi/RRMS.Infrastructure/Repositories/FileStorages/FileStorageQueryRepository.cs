using RRMS.Application.Interfaces.Repositories.FileStorages;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.FileStorages;

public class FileStorageQueryRepository : GenericQueryRepository<FileStorage>, IFileStorageQueryRepository
{
    public FileStorageQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext appDbContext)
        : base(logger, appDbContext)
    {
    }
}
