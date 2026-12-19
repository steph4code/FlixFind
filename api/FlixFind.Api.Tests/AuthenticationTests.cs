using FlixFind.Tests.Shared;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using FlixFind.Api.Account;
using Microsoft.IdentityModel.Tokens;

namespace FlixFind.Api.Tests;

[Collection(PostgresCollection.Name)]
public sealed class AuthenticationTests(PostgresFixture db) : IAsyncLifetime
{
    private readonly TestApiFactory _factory = new(db);

    public Task InitializeAsync() => db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-%'""");

    public async Task DisposeAsync()
    {
        await db.ExecAsync("""DELETE FROM account."user" WHERE cognito_sub LIKE 'test-%'""");
        await _factory.DisposeAsync();
    }

    private async Task<HttpStatusCode> GetAccountAsync(string? token)
    {
        using var client = _factory.CreateClient();
        if (token is not null) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await client.GetAsync("/api/account")).StatusCode;
    }

    [Fact]
    public async Task A_valid_access_token_is_accepted_and_the_user_is_created()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(sub: "test-jwt"));

        var response = await client.GetAsync("/api/account");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False((await response.Content.ReadFromJsonAsync<AccountDto>(new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)
        {
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase) },
        }))!.HasPreferences);
        Assert.Equal(1, await db.ScalarAsync<long>("""SELECT count(*) FROM account."user" WHERE cognito_sub = 'test-jwt'"""));
    }

    [Fact]
    public async Task Saving_preferences_works_end_to_end_with_json()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(sub: "test-json"));

        var response = await client.PutAsJsonAsync("/api/account/preferences", new { subtitles = "english" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"subtitles\":\"english\"", body);
        Assert.Contains("\"hasPreferences\":true", body);
    }

    [Fact]
    public async Task Bad_input_comes_back_as_a_400()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(sub: "test-400"));

        var response = await client.PutAsJsonAsync("/api/account/preferences", new { subtitles = "any", homeCountry = "QQ" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("homeCountry", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task No_token_is_unauthorized() => Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(null));

    [Fact]
    public async Task Featured_pairings_need_no_token()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/pairings/featured")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/pairings")).StatusCode);
    }

    [Fact]
    public async Task Wrong_issuer_is_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(_factory.CreateToken(issuer: "https://evil.example.com/pool")));

    [Fact]
    public async Task Expired_token_is_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(_factory.CreateToken(lifetime: TimeSpan.FromHours(-1))));

    [Fact]
    public async Task Another_app_client_is_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(_factory.CreateToken(clientId: "someone-elses-client")));

    [Fact]
    public async Task Token_without_client_id_is_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(_factory.CreateToken(clientId: null)));

    [Fact]
    public async Task An_id_token_is_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(_factory.CreateToken(tokenUse: "id")));

    [Fact]
    public async Task Token_signed_with_another_key_is_unauthorized()
    {
        var other = new RsaSecurityKey(RSA.Create(2048)) { KeyId = "test-key" };

        Assert.Equal(HttpStatusCode.Unauthorized, await GetAccountAsync(_factory.CreateToken(signWith: other)));
    }

    [Fact]
    public async Task Tags_stay_public()
    {
        using var client = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/tags?type=mood")).StatusCode);
    }
}
