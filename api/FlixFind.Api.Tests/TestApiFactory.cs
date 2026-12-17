using FlixFind.Tests.Shared;
using System.Security.Cryptography;
using FlixFind.Ai.Embedding;
using FlixFind.Api.Auth;
using FlixFind.Api.Search;
using FlixFind.Api.Tests.Search;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace FlixFind.Api.Tests;

/// <summary>
/// The whole API in memory, with Cognito's signing keys replaced by a test key so no request leaves the machine.
/// </summary>
public sealed class TestApiFactory(PostgresFixture db) : WebApplicationFactory<Program>
{
    public const string Region = "us-east-2";
    public const string UserPoolId = "us-east-2_TestPool";
    public const string ClientId = "test-client-id";
    public static string Issuer => $"https://cognito-idp.{Region}.amazonaws.com/{UserPoolId}";

    /// <summary>What the model "understood". Set <see cref="FakeSearchIntentClient.ReplyJson"/> before searching.</summary>
    public FakeSearchIntentClient IntentClient { get; } = new();

    public FakeEmbeddingClient Embeddings { get; } = new();

    public FakeWhyClient WhyClient { get; } = new();

    private readonly RsaSecurityKey _key = new(RSA.Create(2048)) { KeyId = "test-key" };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:FlixFind"] = db.ConnectionString,
            ["Cognito:Region"] = Region,
            ["Cognito:UserPoolId"] = UserPoolId,
            ["Cognito:ClientId"] = ClientId,
            // AddAnthropic validates on start; no test sends a request to Anthropic.
            ["Anthropic:ApiKey"] = "test-key",
            // So does AddVoyage. Search is given fakes below.
            ["Voyage:ApiKey"] = "test-key",
        }));

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<ISearchIntentClient>(IntentClient);
            services.AddSingleton<IEmbeddingClient>(Embeddings);
            services.AddSingleton<IWhyClient>(WhyClient);
        });

        builder.ConfigureServices(services => services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o =>
        {
            // A fixed configuration means the handler never downloads Cognito's metadata.
            var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
            configuration.SigningKeys.Add(_key);
            o.Configuration = configuration;
            o.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration);
        }));
    }

    /// <summary>A signed Cognito-style access token. Override any claim or lifetime to build a bad one.</summary>
    public string CreateToken(
        string sub = "test-user",
        string issuer = null!,
        string? clientId = ClientId,
        string? tokenUse = "access",
        TimeSpan? lifetime = null,
        SecurityKey? signWith = null)
    {
        var now = DateTime.UtcNow;
        var life = lifetime ?? TimeSpan.FromHours(1);
        var claims = new Dictionary<string, object> { ["sub"] = sub };
        if (clientId is not null) claims["client_id"] = clientId;
        if (tokenUse is not null) claims["token_use"] = tokenUse;

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer ?? Issuer,
            Claims = claims,
            // A negative lifetime gives a token that expired well past the allowed clock skew.
            IssuedAt = life < TimeSpan.Zero ? now.AddHours(-3) : now,
            NotBefore = life < TimeSpan.Zero ? now.AddHours(-3) : now.AddMinutes(-1),
            Expires = life < TimeSpan.Zero ? now.Add(life) : now.Add(life),
            SigningCredentials = new SigningCredentials(signWith ?? _key, SecurityAlgorithms.RsaSha256),
        });
    }
}
