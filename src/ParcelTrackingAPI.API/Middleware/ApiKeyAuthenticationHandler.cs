using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ParcelTrackingAPI.API.Middleware;

public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private const string ApiKeyHeaderName = "X-Api-Key";

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder) : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var env = Context.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var validApiKey = Context.RequestServices.GetRequiredService<IConfiguration>()["ApiKey"];

        // In Development with no key configured — bypass auth for convenience
        if (env.IsDevelopment() && string.IsNullOrEmpty(validApiKey))
            return Task.FromResult(AuthenticateResult.Success(CreateTicket()));

        if (!Request.Headers.TryGetValue(ApiKeyHeaderName, out var apiKeyHeaderValues))
            return Task.FromResult(AuthenticateResult.NoResult());

        var providedApiKey = apiKeyHeaderValues.ToString();

        if (string.IsNullOrEmpty(validApiKey) || !string.Equals(providedApiKey, validApiKey, StringComparison.Ordinal))
            return Task.FromResult(AuthenticateResult.Fail("Invalid API Key."));

        return Task.FromResult(AuthenticateResult.Success(CreateTicket()));
    }

    private AuthenticationTicket CreateTicket()
    {
        var claims = new[] { new Claim(ClaimTypes.Name, "ApiKeyUser") };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        return new AuthenticationTicket(principal, Scheme.Name);
    }
}
