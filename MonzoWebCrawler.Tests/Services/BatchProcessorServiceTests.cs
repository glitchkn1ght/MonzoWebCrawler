using System.Net;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Mappers;
using MonzoWebCrawler.Services;

namespace MonzoWebCrawler.UnitTests.Services;

public class BatchProcessorServiceTests
{
    private readonly IPageClient _client;
    private readonly IPageResultMapper _mapper;
    private readonly BatchProcessorService _processor;

    public BatchProcessorServiceTests()
    {
        _client = Substitute.For<IPageClient>();
        _mapper = Substitute.For<IPageResultMapper>();
        _processor = new BatchProcessorService(
            _client, _mapper);
    }

    [Fact]
    public async Task ProcessAsync_ReturnsSuccessfulAndFailedPages()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var failedUri = new Uri("https://crawlme.monzo.com/missing.html");
        using var cancellation = new CancellationTokenSource();
        var successfulResult = new HtmlRequestResult
        {
            RequestedUri = successfulUri, 
            StatusCode = HttpStatusCode.OK, 
            PageHtml = "page HTML"
        };
        
        var failedResult = new HtmlRequestResult
        {
            RequestedUri = failedUri, 
            StatusCode = HttpStatusCode.NotFound,
            PageHtml = string.Empty
        };
        
        var successfulPage = new PageResult
        {
            RequestedUri = successfulUri, IsSuccess = true,
            Links = ["https://crawlme.monzo.com/contact.html"]
        };
        var failedPage = new PageResult { RequestedUri = failedUri, IsSuccess = false, Error = Errors.NonSuccessCodeReceivedFromClient, Links = [] };
        
        _client.RetrieveWebPage(successfulUri, cancellation.Token).Returns(Task.FromResult(successfulResult));
        _client.RetrieveWebPage(failedUri, cancellation.Token).Returns(Task.FromResult(failedResult));
        
        _mapper.MapPage(successfulResult, cancellation.Token).Returns(Task.FromResult(successfulPage));
        _mapper.MapPage(failedResult, cancellation.Token).Returns(Task.FromResult(failedPage));

        var pages = await _processor.ProcessBatch([successfulUri, failedUri], cancellation.Token);

        pages.Should().HaveCount(2);
        pages.Should().Contain(page => ReferenceEquals(page, successfulPage));
        pages.Should().Contain(page => ReferenceEquals(page, failedPage));
        
        await _client.Received(1).RetrieveWebPage(successfulUri, cancellation.Token);
        await _client.Received(1).RetrieveWebPage(failedUri, cancellation.Token);
        await _mapper.Received(1).MapPage(successfulResult, cancellation.Token);
        await _mapper.Received(1).MapPage(failedResult, cancellation.Token);
    }

    [Fact]
    public async Task ProcessAsync_DoesNotMapResponsesAfterCancellation()
    {
        var uri = new Uri("https://crawlme.monzo.com/");
        using var cancellation = new CancellationTokenSource();
        _client.RetrieveWebPage(uri, cancellation.Token).Returns(_ =>
        {
            cancellation.Cancel();
            return Task.FromResult(new HtmlRequestResult { RequestedUri = uri, StatusCode = HttpStatusCode.InternalServerError, PageHtml = string.Empty });
        });

        Func<Task> act = () => _processor.ProcessBatch([uri], cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        await _mapper.DidNotReceiveWithAnyArgs().MapPage(default!, default);
    }

    [Fact]
    public async Task ProcessAsync_ReturnsEachMappedPageWithItsOwnLinks()
    {
        var firstUri = new Uri("https://crawlme.monzo.com/first.html");
        var secondUri = new Uri("https://crawlme.monzo.com/second.html");
        var firstResult = new HtmlRequestResult
        {
            RequestedUri = firstUri, StatusCode = HttpStatusCode.OK, PageHtml = "first HTML"
        };
        var secondResult = new HtmlRequestResult
        {
            RequestedUri = secondUri, StatusCode = HttpStatusCode.OK, PageHtml = "second HTML"
        };
        var firstPage = new PageResult
        {
            RequestedUri = firstUri, IsSuccess = true,
            Links = ["https://crawlme.monzo.com/first-child.html"]
        };
        var secondPage = new PageResult
        {
            RequestedUri = secondUri, IsSuccess = true,
            Links = ["https://crawlme.monzo.com/second-child.html"]
        };
        
        _client.RetrieveWebPage(firstUri, CancellationToken.None).Returns(Task.FromResult(firstResult));
        _client.RetrieveWebPage(secondUri, CancellationToken.None).Returns(Task.FromResult(secondResult));
        
        _mapper.MapPage(firstResult, CancellationToken.None).Returns(Task.FromResult(firstPage));
        _mapper.MapPage(secondResult, CancellationToken.None).Returns(Task.FromResult(secondPage));

        var pages = await _processor.ProcessBatch([firstUri, secondUri], CancellationToken.None);

        pages.Should().HaveCount(2);
        pages.Should().Contain(page => ReferenceEquals(page, firstPage));
        pages.Should().Contain(page => ReferenceEquals(page, secondPage));
        await _mapper.Received(1).MapPage(firstResult, CancellationToken.None);
        await _mapper.Received(1).MapPage(secondResult, CancellationToken.None);
    }
}
