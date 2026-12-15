using System;

namespace Rich_RSS.Feeding;

/// <summary>
/// Default implementation of IFetcherHttpClientFactory using Microsoft.Extensions.Http.
/// </summary>
public class DefaultFetcherHttpClientFactory : IFetcherHttpClientFactory
{
    private readonly IHttpClientFactory _httpClientFactory;

    public DefaultFetcherHttpClientFactory(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
    }

    public HttpClient CreateClient(string name) => _httpClientFactory.CreateClient(name);
}