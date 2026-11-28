using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace FlixFind.Import.Tmdb;

public sealed class TmdbAuthHandler(IOptions<TmdbOptions> options) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ReadAccessToken);

        var response = await base.SendAsync(request, ct);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            var status = response.StatusCode;
            response.Dispose();
            throw new TmdbUnauthorizedException(status);
        }

        return response;
    }
}
