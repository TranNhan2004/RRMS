using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Domain.Constants.Authentication;

namespace RRMS.Api.Authentication;

public sealed class DevelopmentAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "LocalDevelopment";
    private readonly IHostEnvironment _environment;

    public DevelopmentAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory loggerFactory,
        UrlEncoder encoder,
        IHostEnvironment environment) : base(options, loggerFactory, encoder)
    {
        _environment = environment;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!_environment.IsDevelopment())
        {
            return Task.FromResult(AuthenticateResult.Fail("Development authentication is unavailable."));
        }

        var currentUserContext = Context.RequestServices.GetRequiredService<ICurrentUserContext>();
        var userId = currentUserContext.GetRequiredUserId().ToString();
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Name, userId),
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(AuthenticationClaimTypes.Subject, userId)
        ], SchemeName);
        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
