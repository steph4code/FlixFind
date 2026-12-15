using System.ComponentModel.DataAnnotations;

namespace FlixFind.Api.Auth;

/// <summary>Non-secret Amazon Cognito settings (section "Cognito"). Pool and client IDs are public identifiers.</summary>
public sealed class CognitoOptions
{
    public const string SectionName = "Cognito";

    [Required(ErrorMessage = "Missing Cognito:Region (for example us-east-2).")]
    public string Region { get; set; } = "";

    [Required(ErrorMessage = "Missing Cognito:UserPoolId (for example us-east-2_AbCdEfGhI).")]
    public string UserPoolId { get; set; } = "";

    [Required(ErrorMessage = "Missing Cognito:ClientId (the app client the web app signs in with).")]
    public string ClientId { get; set; } = "";

    /// <summary>The token issuer. Signing keys come from <c>{Authority}/.well-known/jwks.json</c>.</summary>
    public string Authority => $"https://cognito-idp.{Region}.amazonaws.com/{UserPoolId}";
}
