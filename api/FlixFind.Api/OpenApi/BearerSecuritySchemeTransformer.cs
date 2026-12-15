using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace FlixFind.Api.OpenApi;

/// <summary>Declares the HTTP bearer (JWT) scheme once. Operations opt in through <see cref="AuthorizeOperationTransformer"/>.</summary>
public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "A Cognito access token.",
        };
        return Task.CompletedTask;
    }
}
