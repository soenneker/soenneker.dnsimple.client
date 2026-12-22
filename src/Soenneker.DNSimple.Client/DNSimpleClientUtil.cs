using System;
using Microsoft.Extensions.Configuration;
using Soenneker.DNSimple.Client.Abstract;
using Soenneker.Extensions.Configuration;
using Soenneker.Utils.HttpClientCache.Abstract;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Dtos.HttpClientOptions;

namespace Soenneker.DNSimple.Client;

/// <inheritdoc cref="IDNSimpleClientUtil"/>
public sealed class DNSimpleClientUtil : IDNSimpleClientUtil
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _configuration;

    private static readonly Uri _prodBaseUrl = new("https://api.dnsimple.com/v2/", UriKind.Absolute);
    private static readonly Uri _testBaseUrl = new("https://api.sandbox.dnsimple.com/v2/", UriKind.Absolute);
    private string? _clientId;

    public DNSimpleClientUtil(IHttpClientCache httpClientCache, IConfiguration configuration)
    {
        _httpClientCache = httpClientCache;
        _configuration = configuration;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(Volatile.Read(ref _clientId) ?? InitializeCacheKey(), _configuration, static configuration =>
        {
            var test = bool.Parse(configuration.GetStringStrict("DNSimple:Test"));
            Uri baseUrl = test ? _testBaseUrl : _prodBaseUrl;

            var token = configuration.GetStringStrict("DNSimple:Token");

            return new HttpClientOptions
            {
                BaseAddress = baseUrl,
                DefaultRequestHeaders = new System.Collections.Generic.Dictionary<string, string>
                {
                    {"Authorization", "Bearer " + token}
                }
            };
        }, cancellationToken);
    }

    private string InitializeCacheKey()
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.NewGuid().TryWriteBytes(bytes);
        string key = System.Buffers.Text.Base64Url.EncodeToString(bytes);
        return Interlocked.CompareExchange(ref _clientId, key, null) ?? key;
    }

    public void Dispose()
    {
        if (Volatile.Read(ref _clientId) is { } key)
            _httpClientCache.RemoveSync(key);
    }

    public ValueTask DisposeAsync()
    {
        return Volatile.Read(ref _clientId) is { } key ? _httpClientCache.Remove(key) : default;
    }
}
