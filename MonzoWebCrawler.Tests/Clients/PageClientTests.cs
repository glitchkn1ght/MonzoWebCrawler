using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Clients;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace MonzoWebCrawler.UnitTests.Clients;

public class PageClientTests : IDisposable
{
    private readonly WireMockServer _server;
    private readonly HttpClient _httpClient;
    private readonly PageClient _client;
    private readonly Uri _pageUrl;

    public PageClientTests()
    {
        _server = WireMockServer.Start();
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        _client = new PageClient(NullLogger<PageClient>.Instance, _httpClient);
        _pageUrl = new Uri($"{_server.Urls[0]}/page");
    }

    [Fact]
    public async Task RetrieveWebPage_ReturnsRequestedUriStatusAndResponseBody()
    {
        _server.Given(Request.Create().WithPath("/page").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(HttpStatusCode.OK)
                .WithHeader("Content-Type", "text/html")
                .WithBody("page HTML"));

        var result = await _client.RetrieveWebPage(_pageUrl, CancellationToken.None);

        result.RequestedUri.Should().Be(_pageUrl);
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        result.PageHtml.Should().Be("page HTML");
        _server.FindLogEntries(Request.Create().WithPath("/page").UsingGet())
            .Should().ContainSingle();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task RetrieveWebPage_PreservesUnsuccessfulStatusAndOmitsHtml(HttpStatusCode statusCode)
    {
        _server.Given(Request.Create().WithPath("/page").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(statusCode)
                .WithBody("PageResult not found"));

        var result = await _client.RetrieveWebPage(_pageUrl, CancellationToken.None);

        result.RequestedUri.Should().Be(_pageUrl);
        result.StatusCode.Should().Be(statusCode);
        result.PageHtml.Should().BeEmpty();
    }

    [Fact]
    public async Task RetrieveWebPage_PreservesRequestedUriWhenRequestFails()
    {
        // Stop the local server to exercise a real connection failure.
        _server.Stop();

        var result = await _client.RetrieveWebPage(_pageUrl, CancellationToken.None);

        result.RequestedUri.Should().Be(_pageUrl);
        result.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        result.PageHtml.Should().BeEmpty();
    }

    [Fact]
    public async Task RetrieveWebPage_PropagatesCallerCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Func<Task> act = () => _client.RetrieveWebPage(_pageUrl, cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _server.Dispose();
    }
}
