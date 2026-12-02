using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Services;

public class BatchProcessorServiceTests
{
    [Fact]
    public async Task ProcessAsync_ExtractsSuccessfulPagesAndSkipsFailedPages()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var failedUri = new Uri("https://crawlme.monzo.com/missing.html");
        using var cancellation = new CancellationTokenSource();
        using var document = new HtmlParser().ParseDocument(
            "<a href='https://crawlme.monzo.com/contact.html'>Contact</a>");
        var link = document.QuerySelector("a").Should().BeAssignableTo<IHtmlAnchorElement>().Which;
        var requests = new List<string>();
        var extractions = new List<Uri>();
        var client = new StubCrawlClient((uri, token) =>
        {
            token.Should().Be(cancellation.Token);
            requests.Add(uri);
            return Task.FromResult(uri == successfulUri.ToString() ? "page HTML" : string.Empty);
        });
        var retriever = new StubLinkRetriever((uri, html, token) =>
        {
            token.Should().Be(cancellation.Token);
            html.Should().Be("page HTML");
            extractions.Add(uri);
            return Task.FromResult(new HashSet<IHtmlAnchorElement> { link });
        });
        var processor = new BatchProcessorService(
            client, retriever, NullLogger<BatchProcessorService>.Instance);

        var links = await processor.ProcessAsync(
            [successfulUri, failedUri], cancellation.Token);

        requests.Should().Equal(successfulUri.ToString(), failedUri.ToString());
        extractions.Should().ContainSingle().Which.Should().Be(successfulUri);
        links.Should().ContainSingle().Which.Should().BeSameAs(link);
    }

    private sealed class StubCrawlClient(
        Func<string, CancellationToken, Task<string>> retrieve) : ICrawlClient
    {
        public Task<string> RetrieveWebPage(string uri, CancellationToken cancellationToken)
            => retrieve(uri, cancellationToken);
    }

    private sealed class StubLinkRetriever(
        Func<Uri, string, CancellationToken, Task<HashSet<IHtmlAnchorElement>>> retrieve)
        : ILinkRetriever
    {
        public Task<HashSet<IHtmlAnchorElement>> RetrievePageLinks(
            Uri uriVisited, string html, CancellationToken cancellationToken)
            => retrieve(uriVisited, html, cancellationToken);
    }
}
