using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Services;

public class BatchProcessorServiceTests
{
    private readonly IPageClient _client;
    private readonly ILinkRetriever _retriever;
    private readonly BatchProcessorService _processor;

    public BatchProcessorServiceTests()
    {
        _client = Substitute.For<IPageClient>();
        _retriever = Substitute.For<ILinkRetriever>();
        _processor = new BatchProcessorService(
            _client, _retriever, NullLogger<BatchProcessorService>.Instance);
    }

    [Fact]
    public async Task ProcessAsync_ExtractsSuccessfulPagesAndSkipsFailedPages()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var failedUri = new Uri("https://crawlme.monzo.com/missing.html");
        using var cancellation = new CancellationTokenSource();

        var link = Substitute.For<IHtmlAnchorElement>();

        _client.RetrieveWebPage(successfulUri.ToString(), cancellation.Token)
            .Returns(Task.FromResult("page HTML"));

        _client.RetrieveWebPage(failedUri.ToString(), cancellation.Token)
            .Returns(Task.FromResult(string.Empty));

        _retriever.RetrievePageLinks(successfulUri, "page HTML", cancellation.Token)
            .Returns(Task.FromResult(new HashSet<IHtmlAnchorElement> { link }));

        var links = await _processor.ProcessAsync(
            [successfulUri, failedUri], cancellation.Token);

        links.Should().ContainSingle().Which.Should().BeSameAs(link);

        await _client.Received(1).RetrieveWebPage(successfulUri.ToString(), cancellation.Token);
        await _client.Received(1).RetrieveWebPage(failedUri.ToString(), cancellation.Token);

        await _retriever.Received(1).RetrievePageLinks(successfulUri, "page HTML", cancellation.Token);
        await _retriever.ReceivedWithAnyArgs(1).RetrievePageLinks(default!, default!, default);
    }
}
