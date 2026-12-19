using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Tests.Persistence;

internal static class TestQueryContext
{
    private static readonly ConditionalWeakTable<RRMSCommandDbContext, StrongBox<string>> DatabaseNames = new();

    public static RRMSCommandDbContext CreateCommand()
    {
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var context = new RRMSCommandDbContext(options);
        DatabaseNames.Add(context, new StrongBox<string>(databaseName));
        return context;
    }

    public static RRMSQueryDbContext Create(RRMSCommandDbContext commandContext, string? databaseName = null)
    {
        var builder = new DbContextOptionsBuilder<RRMSQueryDbContext>();
        if (databaseName is not null)
        {
            builder.UseInMemoryDatabase(databaseName);
        }
        else if (DatabaseNames.TryGetValue(commandContext, out var storedName))
        {
            builder.UseInMemoryDatabase(storedName.Value!);
        }
        else
        {
            builder.UseNpgsql(commandContext.Database.GetDbConnection());
        }

        return new RRMSQueryDbContext(builder.Options);
    }
}
