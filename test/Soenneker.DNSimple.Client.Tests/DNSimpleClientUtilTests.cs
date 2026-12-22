using Soenneker.Utils.HttpClientCache;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.DNSimple.Client.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.DNSimple.Client.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class DNSimpleClientUtilTests : HostedUnitTest
{
    private readonly IDNSimpleClientUtil _util;

    public DNSimpleClientUtilTests(Host host) : base(host)
    {
        _util = Resolve<IDNSimpleClientUtil>(true);
    }

    [Test]
    public async Task ConcurrentFirstCallsShareOneClient(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["DNSimple:Test"] = "false";
        config["DNSimple:Token"] = "test-key";
        await using var provider = new DNSimpleClientUtil(cache, config);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<System.Net.Http.HttpClient> GetClient()
        {
            await start.Task;
            return await provider.Get(cancellationToken);
        }

        var calls = new Task<System.Net.Http.HttpClient>[16];
        for (int i = 0; i < calls.Length; i++)
            calls[i] = GetClient();

        start.SetResult();
        var clients = await Task.WhenAll(calls);
        foreach (var client in clients)
        {
            if (!ReferenceEquals(clients[0], client))
                throw new InvalidOperationException("Concurrent callers received different clients.");
        }
    }

    [Test]
    public void Default()
    {

    }
}
