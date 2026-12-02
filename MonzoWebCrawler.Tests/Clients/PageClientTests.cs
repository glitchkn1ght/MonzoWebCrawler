using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Clients;

namespace MonzoWebCrawler.UnitTests.Clients;

public class PageClientTests : IDisposable
{
    private readonly HttpMessageHandlerAdapter _handler;
    private readonly HttpClient _httpClient;
    private readonly PageClient _client;

    public PageClientTests()
    {
        _handler = Substitute.For<HttpMessageHandlerAdapter>();
        _handler.SendRequestAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(Response(HttpStatusCode.OK)));
        _httpClient = new HttpClient(_handler);
        _client = new PageClient(NullLogger<PageClient>.Instance, _httpClient);
    }

    [Fact]
    public async Task RetrieveWebPage_ReturnsResponseBody()
    {
        var result = await _client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().Be("page HTML");
        await _handler.Received().SendRequestAsync(
            Arg.Is<HttpRequestMessage>(request =>
                request.Method == HttpMethod.Get && request.RequestUri == new Uri("https://example.com/")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RetrieveWebPage_ReturnsEmptyForUnsuccessfulResponse()
    {
        _handler.SendRequestAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(Response(HttpStatusCode.NotFound)));

        var result = await _client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task RetrieveWebPage_ReturnsEmptyForRequestFailure()
    {
        _handler.SendRequestAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<HttpResponseMessage>(new HttpRequestException("Connection reset")));

        var result = await _client.RetrieveWebPage("https://example.com/", CancellationToken.None);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task RetrieveWebPage_PropagatesCallerCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _handler.SendRequestAsync(Arg.Any<HttpRequestMessage>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromCanceled<HttpResponseMessage>(call.Arg<CancellationToken>()));

        Func<Task> act = () => _client.RetrieveWebPage("https://example.com/", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }

    private static HttpResponseMessage Response(HttpStatusCode status)
        => new(status) { Content = new StringContent("page HTML") };

    // Expose a public abstract method for NSubstitute to intercept; SendAsync is protected.
    public abstract class HttpMessageHandlerAdapter : HttpMessageHandler
    {
        public abstract Task<HttpResponseMessage> SendRequestAsync(
            HttpRequestMessage request, CancellationToken cancellationToken);

        protected sealed override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
            => SendRequestAsync(request, cancellationToken);
    }
}
