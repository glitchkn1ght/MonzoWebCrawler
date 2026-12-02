using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Config;

namespace MonzoWebCrawler.UnitTests.Clients;

public class PageClientTests
{
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task RetrieveWebPage_RetriesTransientResponses(HttpStatusCode transientStatus)
    {
        var handler = new StubHandler(attempt => Response(
            attempt == 1 ? transientStatus : HttpStatusCode.OK));
        using var provider = CreateProvider(handler);
        var client = provider.GetRequiredService<IPageClient>();

        var result = await client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().Be("page HTML");
        handler.Attempts.Should().Be(2);
    }

    [Fact]
    public async Task RetrieveWebPage_DoesNotRetryNotFound()
    {
        var handler = new StubHandler(_ => Response(HttpStatusCode.NotFound));
        using var provider = CreateProvider(handler);
        var client = provider.GetRequiredService<IPageClient>();

        var result = await client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().BeEmpty();
        handler.Attempts.Should().Be(1);
    }

    [Fact]
    public async Task RetrieveWebPage_StopsAfterThreeRetries()
    {
        var handler = new StubHandler(_ => Response(HttpStatusCode.ServiceUnavailable));
        using var provider = CreateProvider(handler);
        var client = provider.GetRequiredService<IPageClient>();

        var result = await client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().BeEmpty();
        handler.Attempts.Should().Be(4);
    }

    [Fact]
    public async Task RetrieveWebPage_RetriesTransportFailures()
    {
        var handler = new StubHandler(attempt => attempt == 1
            ? throw new HttpRequestException("Connection reset")
            : Response(HttpStatusCode.OK));
        using var provider = CreateProvider(handler);
        var client = provider.GetRequiredService<IPageClient>();

        var result = await client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().Be("page HTML");
        handler.Attempts.Should().Be(2);
    }

    [Fact]
    public async Task RetrieveWebPage_PropagatesCallerCancellationWithoutSending()
    {
        var handler = new StubHandler(_ => Response(HttpStatusCode.OK));
        using var provider = CreateProvider(handler);
        var client = provider.GetRequiredService<IPageClient>();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Func<Task> act = () => client.RetrieveWebPage("https://example.com/", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        handler.Attempts.Should().Be(0);
    }

    private static ServiceProvider CreateProvider(StubHandler handler)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions<CrawlerOptions>();
        services.AddPageClient().ConfigurePrimaryHttpMessageHandler(() => handler);
        // Exercise the production pipeline without real retry delays or network requests.
        services.ConfigureAll<HttpStandardResilienceOptions>(options =>
        {
            options.Retry.Delay = TimeSpan.Zero;
            options.Retry.UseJitter = false;
        });
        return services.BuildServiceProvider();
    }

    private static HttpResponseMessage Response(HttpStatusCode status)
        => new(status) { Content = new StringContent("page HTML") };

    private sealed class StubHandler(Func<int, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Attempts { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(respond(++Attempts));
        }
    }
}
