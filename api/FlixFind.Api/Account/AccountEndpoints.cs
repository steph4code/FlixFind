using System.Security.Claims;
using FlixFind.Api.Auth;
using FlixFind.Api.Services;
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

        return routes;
    }

    public static async Task<Ok<AccountDto>> GetAccount(ClaimsPrincipal principal, AccountService accounts, CancellationToken ct) =>
        TypedResults.Ok(await accounts.GetAsync(principal.GetSub(), ct));

    public static async Task<Results<Ok<AccountDto>, ValidationProblem>> SavePreferences(
        SavePreferencesRequest request,
        ClaimsPrincipal principal,
        AccountService accounts,
        CancellationToken ct)
    {
        var result = await accounts.SavePreferencesAsync(principal.GetSub(), request, ct);
        return result.Errors is { } errors
            ? TypedResults.ValidationProblem(errors)
            : TypedResults.Ok(result.Account!);
    }
}
