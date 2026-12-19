using RRMS.Application.Interfaces.Repositories.FileStorages;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.FileStorages;

public class FileStorageCommandRepository : GenericCommandRepository<FileStorage>, IFileStorageCommandRepository
{
    public FileStorageCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
