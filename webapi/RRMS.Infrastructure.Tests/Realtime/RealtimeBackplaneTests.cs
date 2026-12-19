using RRMS.Application.Interfaces.Repositories.Users;
using RRMS.Infrastructure.Repositories.Notifications;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Services.Notifications;
using RRMS.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using RRMS.Application.Models.Notifications;
using RRMS.Domain.Constants.Realtime;
using RRMS.Infrastructure.Options;
using RRMS.Api.Hubs;
using RRMS.Infrastructure.Services.Realtime;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Infrastructure.Services.Authentication;
using StackExchange.Redis;
using Xunit;

namespace RRMS.Infrastructure.Tests.Realtime;

public class NotificationRedisFactAttribute : FactAttribute
{
    public NotificationRedisFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_REDIS")) ||
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES")))
        {
            Skip = "Set RRMS_TEST_NOTIFICATION_REDIS and RRMS_TEST_NOTIFICATION_POSTGRES to run SignalR backplane tests.";
        }
    }
}

public class RealtimeBackplaneTests
{
    [NotificationRedisFact]
    public async Task PublishToUserAsync_ShouldDeliverRecipientPayloadAcrossInstances_WhenConnectedToAnotherHost()
    {
        // Arrange
        var redis = Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_REDIS")!;
        var prefix = $"rrms:test:{Guid.NewGuid():N}";
        var userId = Guid.NewGuid();
        await using var first = await StartHostAsync(redis, prefix);
        await using var second = await StartHostAsync(redis, prefix);
        var address = first.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        await using var client = new HubConnectionBuilder().WithUrl($"{address}/hubs/realtime", options =>
        {
            options.Transports = HttpTransportType.WebSockets;
            options.SkipNegotiation = true;
            options.Headers["X-Test-User"] = userId.ToString();
        }).Build();
        var received = new TaskCompletionSource<NotificationItemResponseModel>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.On<NotificationItemResponseModel>(RealtimeEvents.NotificationCreated, payload => received.TrySetResult(payload));
        await using var otherClient = new HubConnectionBuilder().WithUrl($"{address}/hubs/realtime", options =>
        {
            options.Transports = HttpTransportType.WebSockets;
            options.SkipNegotiation = true;
            options.Headers["X-Test-User"] = Guid.NewGuid().ToString();
        }).Build();
        var otherReceived = new TaskCompletionSource<NotificationItemResponseModel>(TaskCreationOptions.RunContinuationsAsynchronously);
        otherClient.On<NotificationItemResponseModel>(RealtimeEvents.NotificationCreated, payload => otherReceived.TrySetResult(payload));
        await client.StartAsync();
        await otherClient.StartAsync();
        var publisher = second.Services.GetRequiredService<SignalRRealtimePublisher<RealtimeHub>>();
        await using var connection = new NpgsqlConnection(Environment.GetEnvironmentVariable("RRMS_TEST_NOTIFICATION_POSTGRES"));
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TEMP TABLE notifications (
                id uuid PRIMARY KEY, user_id uuid NOT NULL, title text NOT NULL, content text NOT NULL,
                data jsonb NULL, read_at timestamptz NULL,
                created_at timestamptz NOT NULL, created_by_id uuid NULL, updated_at timestamptz NULL,
                updated_by_id uuid NULL, deleted_at timestamptz NULL, deleted_by_id uuid NULL
            )
            """;
        await command.ExecuteNonQueryAsync();
        var logger = new Mock<Serilog.ILogger>().Object;
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseNpgsql(connection).Options;
        await using var database = new RRMSCommandDbContext(options);
        var userRepository = new Mock<IUserQueryRepository>();
        userRepository.Setup(repository => repository.FindActiveUserCountAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(1);
        var notificationCommandService = new NotificationCommandService(new NotificationCommandRepository(logger, database),
            Mock.Of<ICurrentUserContext>(), database, userRepository.Object, Mock.Of<ICacheService>(), logger);
        var service = new NotificationSenderService(notificationCommandService, publisher,
            second.Services.GetRequiredService<IHostApplicationLifetime>(), logger);
        var request = new SendNotificationRequestModel
        {
            Title = "Title",
            Content = "Content",
            Data = JsonSerializer.SerializeToElement(new
            {
                roomId = 42
            })
        };

        // Act
        await service.SendAsync(userId, request);
        var persisted = await database.Notifications.AsNoTracking().FirstOrDefaultAsync();
        var actual = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        persisted.Should().NotBeNull();
        actual.Id.Should().Be(persisted!.Id);
        actual.CreatedAt.Should().Be(persisted.CreatedAt);
        actual.Title.Should().Be(request.Title);
        actual.Data!.RootElement.GetProperty("roomId").GetInt32().Should().Be(42);
        var unrelatedDelivery = () => otherReceived.Task.WaitAsync(TimeSpan.FromMilliseconds(500));
        await unrelatedDelivery.Should().ThrowAsync<TimeoutException>();
    }

    private static async Task<WebApplication> StartHostAsync(string redis, string prefix)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(new Mock<Serilog.ILogger>().Object);
        builder.Services.AddOptions<AuthOptions>();
        builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redis));
        builder.Services.AddSingleton<RedisTicketStore>();
        builder.Services.AddScoped<SessionCookieService>();
        builder.Services.AddAuthentication("test").AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>("test", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddSignalR().AddStackExchangeRedis(redis, options => options.Configuration.ChannelPrefix = RedisChannel.Literal(prefix));
        builder.Services.AddSingleton<SignalRRealtimePublisher<RealtimeHub>>();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHub<RealtimeHub>("/hubs/realtime", options => options.Transports = HttpTransportType.WebSockets);
        await app.StartAsync();
        return app;
    }
}

public class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var userId = Request.Headers["X-Test-User"].ToString();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId)
        }, Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}
