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
    private readonly CrawlerOptions _crawlerOptions;
    private readonly UriValidatorOptions _validatorOptions;

    public CrawlServiceTests()
    {
        _startingUri = new Uri("https://crawlme.monzo.com/");
        _processor = Substitute.For<IBatchProcessorService>();
        _crawlerOptions = new CrawlerOptions { StartingUrl = _startingUri.ToString() };
        _validatorOptions = new UriValidatorOptions();
        _crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, _processor, Options.Create(_crawlerOptions),
            new UriValidator(NullLogger<UriValidator>.Instance, Options.Create(_validatorOptions)));
    }

    [Fact]
    public async Task Crawl_VisitsNewInternalUrlsOnceAndSkipsExternalUrls()
    {
        var contactUri = new Uri("https://crawlme.monzo.com/contact.html");
        using var cancellation = new CancellationTokenSource();
        var startingPage = CreatePage(_startingUri,
            _startingUri, contactUri, contactUri, new Uri("https://example.com/"));
        var contactPage = CreatePage(contactUri, _startingUri, contactUri);
        var batches = new List<Uri[]>();
        _processor.ProcessAsync(
                Arg.Do<IEnumerable<Uri>>(urls => batches.Add([.. urls])), cancellation.Token)
            .Returns(Task.FromResult<HashSet<Page>>([startingPage]),
                Task.FromResult<HashSet<Page>>([contactPage]));

        await _crawler.Crawl(cancellation.Token);

        batches.Should().HaveCount(2);
        await _processor.ReceivedWithAnyArgs(2).ProcessAsync(default!, default);
        batches[0].Should().ContainSingle().Which.Should().Be(_startingUri);
        batches[1].Should().ContainSingle().Which.Should().Be(contactUri);
    }

    [Fact]
    public async Task Crawl_DiscoversLinksFromEveryPageInABatch()
    {
        var firstUri = new Uri("https://crawlme.monzo.com/first.html");
        var secondUri = new Uri("https://crawlme.monzo.com/second.html");
        var thirdUri = new Uri("https://crawlme.monzo.com/third.html");
        var fourthUri = new Uri("https://crawlme.monzo.com/fourth.html");
        var startingPage = CreatePage(_startingUri, firstUri, secondUri);
        var firstPage = CreatePage(firstUri, thirdUri);
        var secondPage = CreatePage(secondUri, thirdUri, fourthUri);
        var batches = new List<Uri[]>();
        _processor.ProcessAsync(
                Arg.Do<IEnumerable<Uri>>(urls => batches.Add([.. urls])), CancellationToken.None)
            .Returns(Task.FromResult<HashSet<Page>>([startingPage]),
                Task.FromResult<HashSet<Page>>([firstPage, secondPage]),
                Task.FromResult(new HashSet<Page>()));

        await _crawler.Crawl(CancellationToken.None);

        batches.Should().HaveCount(3);
        batches[0].Should().Equal(_startingUri);
        batches[1].Should().BeEquivalentTo(new[] { firstUri, secondUri });
        batches[2].Should().BeEquivalentTo(new[] { thirdUri, fourthUri });
        await _processor.ReceivedWithAnyArgs(3).ProcessAsync(default!, default);
    }

    [Fact]
    public async Task Crawl_PropagatesBatchProcessorFailures()
    {
        var failure = new HttpRequestException("Request failed");
        _processor.ProcessAsync(Arg.Any<IEnumerable<Uri>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<HashSet<Page>>(failure));

        Func<Task> act = () => _crawler.Crawl(CancellationToken.None);

        var assertion = await act.Should().ThrowExactlyAsync<HttpRequestException>();

        assertion.Which.Should().BeSameAs(failure);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a URL")]
    [InlineData("/relative/path")]
    [InlineData("ftp://crawlme.monzo.com/file")]
    [InlineData("https://monzo.com/")]
    [InlineData("https://community.monzo.com/")]
    [InlineData("https://example.com/")]
    public async Task Crawl_ReturnsWithoutProcessingWhenConfiguredStartingUrlIsInvalid(string url)
    {
        _crawlerOptions.StartingUrl = url;

        Func<Task> act = () => _crawler.Crawl(CancellationToken.None);

        await act.Should().NotThrowAsync();
        await _processor.DidNotReceiveWithAnyArgs().ProcessAsync(default!, default);
    }

    [Fact]
    public async Task Crawl_AcceptsStartingUrlMatchingCustomConfiguredHost()
    {
        _validatorOptions.AllowedHost = "docs.example.com";
        _crawlerOptions.StartingUrl = "https://docs.example.com/guides/";
        var startingUri = new Uri(_crawlerOptions.StartingUrl);
        _processor.ProcessAsync(Arg.Any<IEnumerable<Uri>>(), CancellationToken.None)
            .Returns(Task.FromResult(new HashSet<Page>()));

        await _crawler.Crawl(CancellationToken.None);

        await _processor.Received(1).ProcessAsync(
            Arg.Is<IEnumerable<Uri>>(urls => urls.SequenceEqual(new[] { startingUri })), CancellationToken.None);
    }

    private static Page CreatePage(Uri uri, params Uri[] linkedUris)
        => new() { Uri = uri, Links = linkedUris.Select(link => link.ToString()).ToHashSet() };
}
