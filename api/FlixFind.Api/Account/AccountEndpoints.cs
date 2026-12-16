using System.Security.Claims;
using FlixFind.Api.Auth;
using FlixFind.Api.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.Account;

public static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder routes)
    {
        var account = routes.MapGroup("/account")
            .RequireAuthorization()
            .WithTags("Account");

        account.MapGet("/", GetAccount)
            .WithName("GetAccount")
            .WithSummary("Get my profile")
            .WithDescription("Returns the signed-in person's saved preferences. Creates their account record on the first request.")
            .Produces<AccountDto>()
            .Produces(StatusCodes.Status401Unauthorized);

        account.MapPut("/preferences", SavePreferences)
            .WithName("SavePreferences")
            .WithSummary("Save my preferences")
            .WithDescription("Replaces the person's subtitles and home country completely, so repeating a request changes nothing. Creates their account record if needed.")
            .Produces<AccountDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        account.MapGet("/services", GetServices)
            .WithName("GetMyServices")
            .WithSummary("Get my streaming services")
            .WithDescription("Returns the ids of the streaming services the signed-in person has picked.")
            .Produces<MyServicesDto>()
            .Produces(StatusCodes.Status401Unauthorized);

        account.MapPut("/services", SaveServices)
            .WithName("SaveMyServices")
            .WithSummary("Save my streaming services")
            .WithDescription("Replaces the person's home country and streaming services completely, so repeating a request changes nothing. Every service must be offered in that country. Leaves subtitles alone.")
            .Produces<MyServicesDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        account.MapGet("/filters", GetFilters)
            .WithName("GetMyFilters")
            .WithSummary("Get my default filters")
            .WithDescription("Returns the signed-in person's default lowest rating, fewest votes and content warnings to leave out. Null means no limit.")
            .Produces<MyFiltersDto>()
            .Produces(StatusCodes.Status401Unauthorized);

        account.MapPut("/filters", SaveFilters)
            .WithName("SaveMyFilters")
            .WithSummary("Save my default filters")
            .WithDescription("Replaces the person's default rating, votes and content warnings completely, so repeating a request changes nothing. The rating and votes must be ones the filter options offer, and every warning must be an active content warning. Leaves subtitles and home country alone.")
            .Produces<MyFiltersDto>()
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized);

        return routes;
    }

    public static async Task<Ok<MyFiltersDto>> GetFilters(ClaimsPrincipal principal, AccountService accounts, CancellationToken ct) =>
        TypedResults.Ok(await accounts.GetFiltersAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<MyFiltersDto>, ValidationProblem>> SaveFilters(
        SaveFiltersRequest request,
        ClaimsPrincipal principal,
        AccountService accounts,
        CancellationToken ct) =>
        (await accounts.SaveFiltersAsync(principal.GetSub(), request, ct)).ToHttpResult();

    public static async Task<Ok<MyServicesDto>> GetServices(ClaimsPrincipal principal, AccountService accounts, CancellationToken ct) =>
        TypedResults.Ok(await accounts.GetServicesAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<MyServicesDto>, ValidationProblem>> SaveServices(
        SaveServicesRequest request,
        ClaimsPrincipal principal,
        AccountService accounts,
        CancellationToken ct) =>
        (await accounts.SaveServicesAsync(principal.GetSub(), request, ct)).ToHttpResult();

    public static async Task<Ok<AccountDto>> GetAccount(ClaimsPrincipal principal, AccountService accounts, CancellationToken ct) =>
        TypedResults.Ok(await accounts.GetAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<AccountDto>, ValidationProblem>> SavePreferences(
        SavePreferencesRequest request,
        ClaimsPrincipal principal,
        AccountService accounts,
        CancellationToken ct) =>
        (await accounts.SavePreferencesAsync(principal.GetSub(), request, ct)).ToHttpResult();
}
