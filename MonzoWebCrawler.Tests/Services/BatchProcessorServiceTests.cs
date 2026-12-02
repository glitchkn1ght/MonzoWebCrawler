using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Services;

public class BatchProcessorServiceTests
{
    private readonly IPageClient _client;
    private readonly IPageMapper _mapper;
    private readonly BatchProcessorService _processor;

    public BatchProcessorServiceTests()
    {
        _client = Substitute.For<IPageClient>();
        _mapper = Substitute.For<IPageMapper>();
        _processor = new BatchProcessorService(
            _client, _mapper, NullLogger<BatchProcessorService>.Instance);
    }

    [Fact]
    public async Task ProcessAsync_ReturnsSuccessfulAndFailedPages()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var failedUri = new Uri("https://crawlme.monzo.com/missing.html");
        using var cancellation = new CancellationTokenSource();
        var successfulResult = new PageRequestResult
        {
            RequestedUri = successfulUri, StatusCode = HttpStatusCode.OK, PageHtml = "page HTML"
        };
        var failedResult = new PageRequestResult
        {
            RequestedUri = failedUri, StatusCode = HttpStatusCode.NotFound
        };
        var successfulPage = new Page
        {
            RequestedUri = successfulUri, StatusCode = HttpStatusCode.OK,
            Links = ["https://crawlme.monzo.com/contact.html"]
        };
        var failedPage = new Page { RequestedUri = failedUri, StatusCode = HttpStatusCode.NotFound };
        _client.RetrieveWebPage(successfulUri, cancellation.Token).Returns(Task.FromResult(successfulResult));
        _client.RetrieveWebPage(failedUri, cancellation.Token).Returns(Task.FromResult(failedResult));
        _mapper.MapPage(successfulResult, cancellation.Token).Returns(Task.FromResult(successfulPage));
        _mapper.MapPage(failedResult, cancellation.Token).Returns(Task.FromResult(failedPage));

        var pages = await _processor.ProcessAsync([successfulUri, failedUri], cancellation.Token);

        pages.Should().HaveCount(2);
        pages.Should().Contain(page => ReferenceEquals(page, successfulPage));
        pages.Should().Contain(page => ReferenceEquals(page, failedPage));
        await _client.Received(1).RetrieveWebPage(successfulUri, cancellation.Token);
        await _client.Received(1).RetrieveWebPage(failedUri, cancellation.Token);
        await _mapper.Received(1).MapPage(successfulResult, cancellation.Token);
        await _mapper.Received(1).MapPage(failedResult, cancellation.Token);
    }

    [Fact]
    public async Task ProcessAsync_ReturnsEachMappedPageWithItsOwnLinks()
    {
        var firstUri = new Uri("https://crawlme.monzo.com/first.html");
        var secondUri = new Uri("https://crawlme.monzo.com/second.html");
        var firstResult = new PageRequestResult
        {
            RequestedUri = firstUri, StatusCode = HttpStatusCode.OK, PageHtml = "first HTML"
        };
        var secondResult = new PageRequestResult
        {
            RequestedUri = secondUri, StatusCode = HttpStatusCode.OK, PageHtml = "second HTML"
        };
        var firstPage = new Page
        {
            RequestedUri = firstUri, StatusCode = HttpStatusCode.OK,
            Links = ["https://crawlme.monzo.com/first-child.html"]
        };
        var secondPage = new Page
        {
            RequestedUri = secondUri, StatusCode = HttpStatusCode.OK,
            Links = ["https://crawlme.monzo.com/second-child.html"]
        };
        _client.RetrieveWebPage(firstUri, CancellationToken.None).Returns(Task.FromResult(firstResult));
        _client.RetrieveWebPage(secondUri, CancellationToken.None).Returns(Task.FromResult(secondResult));
        _mapper.MapPage(firstResult, CancellationToken.None).Returns(Task.FromResult(firstPage));
        _mapper.MapPage(secondResult, CancellationToken.None).Returns(Task.FromResult(secondPage));

        var pages = await _processor.ProcessAsync([firstUri, secondUri], CancellationToken.None);

        pages.Should().HaveCount(2);
        pages.Should().Contain(page => ReferenceEquals(page, firstPage));
        pages.Should().Contain(page => ReferenceEquals(page, secondPage));
        await _mapper.Received(1).MapPage(firstResult, CancellationToken.None);
        await _mapper.Received(1).MapPage(secondResult, CancellationToken.None);
    }
}
