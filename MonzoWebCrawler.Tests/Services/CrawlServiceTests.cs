using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Services;

[Collection("Console output")]
public class CrawlServiceTests : IDisposable
{
    private readonly StringWriter _output;
    private readonly TextWriter _originalOutput;
    private readonly IBatchProcessorService _processor;
    private readonly CrawlService _crawler;
    private readonly Uri _startingUri;
    private readonly IOptions<CrawlerOptions> _crawlerOptions;
    private readonly IOptions<UriValidatorOptions> _validatorOptions;

    public CrawlServiceTests()
    {
        _output = new StringWriter();
        _originalOutput = Console.Out;
        Console.SetOut(_output);
        _startingUri = new Uri("https://crawlme.monzo.com/");
        _processor = Substitute.For<IBatchProcessorService>();
        _crawlerOptions = Substitute.For<IOptions<CrawlerOptions>>();
        _crawlerOptions.Value.Returns(new CrawlerOptions { StartingUrl = _startingUri.ToString() });
        _validatorOptions = Substitute.For<IOptions<UriValidatorOptions>>();
        _validatorOptions.Value.Returns(new UriValidatorOptions());
        _crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, _processor, _crawlerOptions,
            new UriValidator(NullLogger<UriValidator>.Instance, _validatorOptions));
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
                Arg.Do<HashSet<Uri>>(urls => batches.Add([.. urls])), cancellation.Token)
            .Returns(Task.FromResult<PageResult[]>([startingPage]),
                Task.FromResult<PageResult[]>([contactPage]));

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
                Arg.Do<HashSet<Uri>>(urls => batches.Add([.. urls])), CancellationToken.None)
            .Returns(Task.FromResult<PageResult[]>([startingPage]),
                Task.FromResult<PageResult[]>([firstPage, secondPage]),
                Task.FromResult(Array.Empty<PageResult>()));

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
        _processor.ProcessAsync(Arg.Any<HashSet<Uri>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<PageResult[]>(failure));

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
    public async Task Crawl_ThrowsWithoutProcessingWhenConfiguredStartingUrlIsInvalid(string url)
    {
        _crawlerOptions.Value.Returns(_crawlerOptions.Value with { StartingUrl = url });

        Func<Task> act = () => _crawler.Crawl(CancellationToken.None);

        await act.Should().ThrowAsync<Exception>()
            .WithMessage($"Starting Uri is not valid {url}");
        await _processor.DidNotReceiveWithAnyArgs().ProcessAsync(default!, default);
    }

    [Fact]
    public async Task Crawl_AcceptsStartingUrlMatchingCustomConfiguredHost()
    {
        _validatorOptions.Value.Returns(_validatorOptions.Value with { AllowedHost = "docs.example.com" });
        _crawlerOptions.Value.Returns(_crawlerOptions.Value with { StartingUrl = "https://docs.example.com/guides/" });
        var startingUri = new Uri(_crawlerOptions.Value.StartingUrl);
        _processor.ProcessAsync(Arg.Any<HashSet<Uri>>(), CancellationToken.None)
            .Returns(Task.FromResult(Array.Empty<PageResult>()));

        await _crawler.Crawl(CancellationToken.None);

        await _processor.Received(1).ProcessAsync(
            Arg.Is<HashSet<Uri>>(urls => urls.SequenceEqual(new[] { startingUri })), CancellationToken.None);
    }

    [Fact]
    public async Task Crawl_ReportsFailedPagesAndContinuesWithoutFollowingTheirLinks()
    {
        var failedUri = new Uri("https://crawlme.monzo.com/private.html");
        var successfulUri = new Uri("https://crawlme.monzo.com/contact.html");
        var nextUri = new Uri("https://crawlme.monzo.com/about.html");
        var ignoredUri = new Uri("https://crawlme.monzo.com/ignored.html");
        var startingPage = CreatePage(_startingUri, failedUri, successfulUri);
        var failedPage = new PageResult
        {
            RequestedUri = failedUri, IsSuccess = false,
            Error = Errors.NonSuccessCodeReceivedFromClient,
            Links = [ignoredUri.ToString()]
        };
        var successfulPage = CreatePage(successfulUri, failedUri, nextUri);
        var batches = new List<Uri[]>();
        _processor.ProcessAsync(
                Arg.Do<HashSet<Uri>>(urls => batches.Add([.. urls])), CancellationToken.None)
            .Returns(Task.FromResult<PageResult[]>([startingPage]),
                Task.FromResult<PageResult[]>([failedPage, successfulPage]),
                Task.FromResult(Array.Empty<PageResult>()));

        await _crawler.Crawl(CancellationToken.None);

        batches.Should().HaveCount(3);
        batches[0].Should().Equal(_startingUri);
        batches[1].Should().BeEquivalentTo(new[] { failedUri, successfulUri });
        batches[2].Should().Equal(nextUri);
        _output.ToString().Should().Contain("Found 4 distinct pages overall.")
            .And.Contain("Sucessfully retrieve html from 2 of thse pages.")
            .And.Contain("Failed to retrieve html from 1 of thse pages.");
        _output.ToString().Split(Environment.NewLine).Should().Contain(line =>
            line.Contains(failedUri.ToString()) && line.Contains(Errors.NonSuccessCodeReceivedFromClient.Detail));
    }

    public void Dispose()
    {
        Console.SetOut(_originalOutput);
        _output.Dispose();
    }
    private static PageResult CreatePage(Uri uri, params Uri[] linkedUris)
        => new() { RequestedUri = uri, IsSuccess = true, Links = linkedUris.Select(link => link.ToString()).ToHashSet() };
}

[CollectionDefinition("Console output", DisableParallelization = true)]
public sealed class ConsoleOutputCollection
{
}