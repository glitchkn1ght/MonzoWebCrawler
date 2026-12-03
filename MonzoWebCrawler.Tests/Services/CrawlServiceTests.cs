using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Output;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Services;

public class CrawlServiceTests
{
    private readonly ICrawlOutput _output = Substitute.For<ICrawlOutput>();
    private readonly IBatchProcessorService _processor;
    private readonly CrawlService _crawler;
    private readonly IPageProcessorService _pageProcessor;
    private readonly CrawlState _state = new();
    private readonly Uri _startingUri;
    private readonly IOptions<CrawlerOptions> _crawlerOptions;
    private readonly IOptions<UriValidatorOptions> _validatorOptions;

    public CrawlServiceTests()
    {
        _startingUri = new Uri("https://crawlme.monzo.com/");
        _processor = Substitute.For<IBatchProcessorService>();
        _pageProcessor = Substitute.For<IPageProcessorService>();
        _crawlerOptions = Substitute.For<IOptions<CrawlerOptions>>();
        _crawlerOptions.Value.Returns(new CrawlerOptions { StartingUrl = _startingUri.ToString() });
        _validatorOptions = Substitute.For<IOptions<UriValidatorOptions>>();
        _validatorOptions.Value.Returns(new UriValidatorOptions());
        _crawler = new CrawlService(
            NullLogger<CrawlService>.Instance, _processor, _crawlerOptions,
            new UriValidator(NullLogger<UriValidator>.Instance, _validatorOptions), _state, _pageProcessor, _output);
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
        _output.DidNotReceiveWithAnyArgs().CrawlCompleted(default, default, default);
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
        _pageProcessor.DidNotReceiveWithAnyArgs().ProcessPages(default!);
        _output.DidNotReceiveWithAnyArgs().CrawlCompleted(default, default, default);
        _state.Pending.Should().BeEmpty();
        _state.Discovered.Should().BeEmpty();
        _state.Succeeded.Should().BeEmpty();
        _state.Failed.Should().BeEmpty();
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
    public async Task Crawl_ProcessesEachBatchAndContinuesWithNewlyQueuedUris()
    {
        var firstUri = new Uri("https://crawlme.monzo.com/first.html");
        var secondUri = new Uri("https://crawlme.monzo.com/second.html");
        var thirdUri = new Uri("https://crawlme.monzo.com/third.html");
        _crawlerOptions.Value.Returns(_crawlerOptions.Value with { BatchSize = 2 });
        using var cancellation = new CancellationTokenSource();
        PageResult[] startingPages = [new() { RequestedUri = _startingUri, IsSuccess = true }];
        PageResult[] childPages = [new() { RequestedUri = firstUri, IsSuccess = true }];
        PageResult[] remainingPages = [new() { RequestedUri = thirdUri, IsSuccess = true }];
        var batches = new List<Uri[]>();
        _processor.ProcessAsync(Arg.Do<HashSet<Uri>>(uris => batches.Add([.. uris])), cancellation.Token)
            .Returns(Task.FromResult(startingPages), Task.FromResult(childPages), Task.FromResult(remainingPages));
        _pageProcessor.When(processor => processor.ProcessPages(startingPages)).Do(_ =>
        {
            _state.Pending.Enqueue(firstUri);
            _state.Pending.Enqueue(secondUri);
            _state.Pending.Enqueue(thirdUri);
        });

        await _crawler.Crawl(cancellation.Token);

        batches.Should().HaveCount(3);
        batches[0].Should().Equal(_startingUri);
        batches[1].Should().Equal(firstUri, secondUri);
        batches[2].Should().Equal(thirdUri);
        _state.Pending.Should().BeEmpty();
        Received.InOrder(() =>
        {
            _pageProcessor.ProcessPages(startingPages);
            _pageProcessor.ProcessPages(childPages);
            _pageProcessor.ProcessPages(remainingPages);
        });
        _pageProcessor.ReceivedWithAnyArgs(3).ProcessPages(default!);
    }

    [Fact]
    public async Task Crawl_PropagatesPageProcessingFailures()
    {
        var failure = new InvalidOperationException("Processing failed");
        PageResult[] pages = [new() { RequestedUri = _startingUri, IsSuccess = true }];
        _processor.ProcessAsync(Arg.Any<HashSet<Uri>>(), CancellationToken.None)
            .Returns(Task.FromResult(pages));
        _pageProcessor.When(processor => processor.ProcessPages(pages)).Do(_ => throw failure);

        Func<Task> act = () => _crawler.Crawl(CancellationToken.None);

        var assertion = await act.Should().ThrowExactlyAsync<InvalidOperationException>();
        assertion.Which.Should().BeSameAs(failure);
        _output.DidNotReceiveWithAnyArgs().CrawlCompleted(default, default, default);
    }

    [Fact]
    public async Task Crawl_DoesNotProcessBatchesWhenCancellationIsRequested()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Func<Task> act = () => _crawler.Crawl(cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _processor.DidNotReceiveWithAnyArgs().ProcessAsync(default!, default);
        _pageProcessor.DidNotReceiveWithAnyArgs().ProcessPages(default!);
        _output.DidNotReceiveWithAnyArgs().CrawlCompleted(default, default, default);
    }

    [Fact]
    public async Task Crawl_ReportsFinalCountsFromSharedState()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/success");
        var failedUri = new Uri("https://crawlme.monzo.com/failure");
        PageResult[] pages = [new() { RequestedUri = _startingUri, IsSuccess = true }];
        _processor.ProcessAsync(Arg.Any<HashSet<Uri>>(), CancellationToken.None)
            .Returns(Task.FromResult(pages));
        _pageProcessor.When(processor => processor.ProcessPages(pages)).Do(_ =>
        {
            _state.Discovered.UnionWith([successfulUri, failedUri]);
            _state.Succeeded.UnionWith([_startingUri, successfulUri]);
            _state.Failed.Add(failedUri);
        });

        await _crawler.Crawl(CancellationToken.None);

        _output.Received(1).CrawlCompleted(3, 2, 1);
    }

}
