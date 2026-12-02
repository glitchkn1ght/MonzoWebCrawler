using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;

namespace MonzoWebCrawler.Tests;

public class CrawlBatchProcessorTests
{
    [Fact]
    public async Task ProcessAsync_ExtractsSuccessfulPagesAndSkipsFailedPages()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var failedUri = new Uri("https://crawlme.monzo.com/missing.html");
        using var cancellation = new CancellationTokenSource();
        using var document = new HtmlParser().ParseDocument(
            "<a href='https://crawlme.monzo.com/contact.html'>Contact</a>");
        var link = Assert.IsAssignableFrom<IHtmlAnchorElement>(document.QuerySelector("a"));
        var requests = new List<string>();
        var extractions = new List<Uri>();
        var client = new StubCrawlClient((uri, token) =>
        {
            Assert.Equal(cancellation.Token, token);
            requests.Add(uri);
            return Task.FromResult(uri == successfulUri.ToString() ? "page HTML" : string.Empty);
        });
        var retriever = new StubLinkRetriever((uri, html, token) =>
        {
            Assert.Equal(cancellation.Token, token);
            Assert.Equal("page HTML", html);
            extractions.Add(uri);
            return Task.FromResult(new HashSet<IHtmlAnchorElement> { link });
        });
        var processor = new CrawlBatchProcessor(
            client, retriever, NullLogger<CrawlBatchProcessor>.Instance);

        var links = await processor.ProcessAsync(
            [successfulUri, failedUri], cancellation.Token);

        Assert.Equal(new[] { successfulUri.ToString(), failedUri.ToString() }, requests);
        Assert.Equal(successfulUri, Assert.Single(extractions));
        Assert.Same(link, Assert.Single(links));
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
