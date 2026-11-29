using System.Net.Http.Headers;

namespace BuildingBlocks.Infrastructure;

public class ServiceTokenHandler : DelegatingHandler
{
    private readonly DevTokenIssuer _issuer;
    private readonly string _subject;

    public ServiceTokenHandler(DevTokenIssuer issuer, string subject)
    {
        ArgumentNullException.ThrowIfNull(issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        _issuer = issuer;
        _subject = subject;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var token = _issuer.CreateToken(_subject, "SERVICE", TimeSpan.FromMinutes(5));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (!request.Headers.Contains("X-Correlation-Id"))
        {
            request.Headers.TryAddWithoutValidation("X-Correlation-Id", Guid.NewGuid().ToString("N"));
        }

        return base.SendAsync(request, cancellationToken);
    }
}
