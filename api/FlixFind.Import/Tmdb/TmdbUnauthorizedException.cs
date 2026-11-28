using System.Net;

namespace FlixFind.Import.Tmdb;

/// <summary>TMDB rejected our token (401 or 403). Retrying can't help, so this stops the import.</summary>
public sealed class TmdbUnauthorizedException(HttpStatusCode status)
    : Exception($"TMDB rejected the access token ({(int)status}). Check Tmdb:ReadAccessToken.")
{
    public HttpStatusCode Status { get; } = status;
}
