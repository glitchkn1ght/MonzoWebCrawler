using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MonzoWebCrawler.Tests;

public class CrawlServiceTests
{
    [Fact]
    public async Task Crawl_VisitsNewInternalUrlsOnceAndSkipsExternalUrls()
    {
        var startingUri = new Uri("https://crawlme.monzo.com/");
        var contactUri = new Uri("https://crawlme.monzo.com/contact.html");
        using var cancellation = new CancellationTokenSource();
        using var document = new HtmlParser().ParseDocument("""
            <a href="https://crawlme.monzo.com/">Home</a>
            <a href="https://crawlme.monzo.com/contact.html">Contact</a>
            <a href="https://crawlme.monzo.com/contact.html">Contact again</a>
            <a href="https://example.com/">External</a>
            """);
        var links = document.QuerySelectorAll("a").Cast<IHtmlAnchorElement>().ToHashSet();
        var batches = new List<Uri[]>();
        var processor = new StubBatchProcessor((urls, token) =>
        {
            Assert.Equal(cancellation.Token, token);
            batches.Add(urls.ToArray());
            return Task.FromResult(batches.Count == 1 ? links : new HashSet<IHtmlAnchorElement>());
        });
        var crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, processor, Options.Create(new CrawlerOptions()));

        await crawler.Crawl(startingUri, cancellation.Token);

        Assert.Equal(2, batches.Count);
        Assert.Equal(startingUri, Assert.Single(batches[0]));
        Assert.Equal(contactUri, Assert.Single(batches[1]));
    }

    [Fact]
    public async Task Crawl_PropagatesBatchProcessorFailures()
    {
        var failure = new HttpRequestException("Request failed");
        var processor = new StubBatchProcessor((_, _) =>
            Task.FromException<HashSet<IHtmlAnchorElement>>(failure));
        var crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, processor, Options.Create(new CrawlerOptions()));

        var actual = await Assert.ThrowsAsync<HttpRequestException>(() =>
            crawler.Crawl(new Uri("https://crawlme.monzo.com/"), CancellationToken.None));

        Assert.Same(failure, actual);
    }

    private sealed class StubBatchProcessor(
        Func<IEnumerable<Uri>, CancellationToken, Task<HashSet<IHtmlAnchorElement>>> process)
        : ICrawlBatchProcessor
    {
        public Task<HashSet<IHtmlAnchorElement>> ProcessAsync(
            IEnumerable<Uri> urls, CancellationToken cancellationToken)
            => process(urls, cancellationToken);
    }
}
