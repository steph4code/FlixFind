using System.Text.Json;
using System.Text.Json.Serialization;
using FlixFind.Api.Auth;
using FlixFind.Api.Catalog;
using FlixFind.Api.Account;
using FlixFind.Api.FilterOptions;
using FlixFind.Api.OpenApi;
using FlixFind.Api.Pairings;
using FlixFind.Api.Reactions;
using FlixFind.Api.Watchlist;
using FlixFind.Api.Titles;
using FlixFind.Api.Monitoring;
using FlixFind.Api.Search;
using FlixFind.Ai;
using FlixFind.Ai.Embedding;
using FlixFind.Api.Common;
using FlixFind.Api.Tags;
using FlixFind.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.UseFlixFindSentry();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(o =>
{
    o.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    o.AddOperationTransformer<AuthorizeOperationTransformer>();
});

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddCognitoAuthentication();
builder.Services.AddApiServices();
builder.Services.AddAnthropic(builder.Configuration);
builder.Services.AddVoyage(builder.Configuration);
builder.Services.AddSearch(builder.Configuration);

// Enums travel as camelCase text ("contentWarning"), never numbers, in JSON and in the OpenAPI document.
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

builder.Services.AddDbContext<FlixFindDbContext>(o =>
    o.UseFlixFindNpgsql(builder.Configuration.GetConnectionString("FlixFind")
        ?? throw new InvalidOperationException("Missing connection string ConnectionStrings:FlixFind.")));

var app = builder.Build();

// Failures and empty 404s answer as application/problem+json, like validation errors do.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// For the load balancer's "are you alive?" ping. Outside /api, so it is not in the OpenAPI document or the
// generated client, and it does not touch the database: a database blip should not make AWS restart the API.
app.MapHealthChecks("/healthz");

var api = app.MapGroup("/api");
api.MapTagEndpoints();
api.MapCatalogEndpoints();
api.MapFilterOptionsEndpoints();
api.MapAccountEndpoints();
api.MapReactionEndpoints();
api.MapWatchlistEndpoints();
api.MapPairingEndpoints();
api.MapTitleEndpoints();
api.MapSearchEndpoints();

app.Run();

// Top-level statements generate an internal Program. Making it public lets WebApplicationFactory<Program> in the tests find the app.
public partial class Program;
