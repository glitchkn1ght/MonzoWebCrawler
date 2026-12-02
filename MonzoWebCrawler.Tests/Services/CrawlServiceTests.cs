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
    private readonly IBatchProcessorService _processor;
    private readonly CrawlService _crawler;
    private readonly Uri _startingUri;

    public CrawlServiceTests()
    {
        _startingUri = new Uri("https://crawlme.monzo.com/");
        _processor = Substitute.For<IBatchProcessorService>();
        _crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, _processor, Options.Create(new CrawlerOptions()),
            new UriValidator(NullLogger<UriValidator>.Instance, Options.Create(new UriValidatorOptions())));
    }

    [Fact]
    public async Task Crawl_VisitsNewInternalUrlsOnceAndSkipsExternalUrls()
    {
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
        
        _processor.ProcessAsync(
                Arg.Do<IEnumerable<Uri>>(urls => batches.Add([.. urls])), cancellation.Token)
            .Returns(Task.FromResult(links), Task.FromResult(new HashSet<IHtmlAnchorElement>()));

        await _crawler.Crawl(_startingUri, cancellation.Token);

        batches.Should().HaveCount(2);
        await _processor.ReceivedWithAnyArgs(2).ProcessAsync(default!, default);
        
        batches[0].Should().ContainSingle().Which.Should().Be(_startingUri);
        batches[1].Should().ContainSingle().Which.Should().Be(contactUri);
    }

    [Fact]
    public async Task Crawl_PropagatesBatchProcessorFailures()
    {
        var failure = new HttpRequestException("Request failed");
        _processor.ProcessAsync(Arg.Any<IEnumerable<Uri>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<HashSet<IHtmlAnchorElement>>(failure));

        Func<Task> act = () =>
            _crawler.Crawl(_startingUri, CancellationToken.None);

        var assertion = await act.Should().ThrowExactlyAsync<HttpRequestException>();

        assertion.Which.Should().BeSameAs(failure);
    }
}
