using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FlixFind.Api.Auth;

public static class CognitoAuthExtensions
{
    /// <summary>The client_id claim Cognito puts on access tokens (they have no aud claim).</summary>
    public const string ClientIdClaim = "client_id";
    public const string TokenUseClaim = "token_use";
    public const string AccessTokenUse = "access";

    public static IServiceCollection AddCognitoAuthentication(this IServiceCollection services)
    {
        services.AddOptions<CognitoOptions>()
            .BindConfiguration(CognitoOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, ConfigureCognitoJwtBearer>();
        services.AddAuthorization();
        return services;
    }

    /// <summary>Reads Cognito settings through IOptions so tests and environments can override them.</summary>
    private sealed class ConfigureCognitoJwtBearer(IOptions<CognitoOptions> cognito) : IConfigureNamedOptions<JwtBearerOptions>
    {
        public void Configure(JwtBearerOptions options) => Configure(JwtBearerDefaults.AuthenticationScheme, options);

        public void Configure(string? name, JwtBearerOptions options)
        {
            if (name != JwtBearerDefaults.AuthenticationScheme) return;
            var settings = cognito.Value;

            // Keep "sub" as "sub" instead of mapping it to a long ClaimTypes URI.
            options.MapInboundClaims = false;
            // Signing keys come from the authority's metadata (fetched on first use, then cached).
            options.Authority = settings.Authority;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = settings.Authority,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(1),
                // Access tokens carry client_id, not aud. That is checked below.
                ValidateAudience = false,
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var claims = context.Principal;
                    if (claims?.FindFirst(TokenUseClaim)?.Value != AccessTokenUse)
                        context.Fail("The token is not an access token.");
                    else if (claims.FindFirst(ClientIdClaim)?.Value != settings.ClientId)
                        context.Fail("The token was issued to a different app client.");
                    return Task.CompletedTask;
                },
            };
        }
    }
}
