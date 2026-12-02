using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Services;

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
            token.Should().Be(cancellation.Token);
            batches.Add([.. urls]);
            return Task.FromResult(batches.Count == 1 ? links : []);
        });
        var crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, processor, Options.Create(new CrawlerOptions()),
            new UriValidator(NullLogger<UriValidator>.Instance, Options.Create(new UriValidatorOptions())));

        await crawler.Crawl(startingUri, cancellation.Token);

        batches.Should().HaveCount(2);
        batches[0].Should().ContainSingle().Which.Should().Be(startingUri);
        batches[1].Should().ContainSingle().Which.Should().Be(contactUri);
    }

    [Fact]
    public async Task Crawl_PropagatesBatchProcessorFailures()
    {
        var failure = new HttpRequestException("Request failed");
        var processor = new StubBatchProcessor((_, _) =>
            Task.FromException<HashSet<IHtmlAnchorElement>>(failure));
        var crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, processor, Options.Create(new CrawlerOptions()),
            new UriValidator(NullLogger<UriValidator>.Instance, Options.Create(new UriValidatorOptions())));

        Func<Task> act = () =>
            crawler.Crawl(new Uri("https://crawlme.monzo.com/"), CancellationToken.None);

        var assertion = await act.Should().ThrowExactlyAsync<HttpRequestException>();

        assertion.Which.Should().BeSameAs(failure);
    }

    private sealed class StubBatchProcessor(
        Func<IEnumerable<Uri>, CancellationToken, Task<HashSet<IHtmlAnchorElement>>> process)
        : IBatchProcessorService
    {
        public Task<HashSet<IHtmlAnchorElement>> ProcessAsync(
            IEnumerable<Uri> urls, CancellationToken cancellationToken)
            => process(urls, cancellationToken);
    }
}
