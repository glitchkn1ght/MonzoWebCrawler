using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Clients;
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
    public async Task ProcessAsync_MapsSuccessfulPagesAndSkipsFailedPages()
    {
        var successfulUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var failedUri = new Uri("https://crawlme.monzo.com/missing.html");
        using var cancellation = new CancellationTokenSource();
        var page = new Page { Uri = successfulUri, Links = ["https://crawlme.monzo.com/contact.html"] };

        _client.RetrieveWebPage(successfulUri.ToString(), cancellation.Token)
            .Returns(Task.FromResult("page HTML"));
        _client.RetrieveWebPage(failedUri.ToString(), cancellation.Token)
            .Returns(Task.FromResult(string.Empty));
        _mapper.MapPage(successfulUri, "page HTML", cancellation.Token)
            .Returns(Task.FromResult(page));

        var pages = await _processor.ProcessAsync(
            [successfulUri, failedUri], cancellation.Token);

        pages.Should().ContainSingle().Which.Should().BeSameAs(page);
        await _client.Received(1).RetrieveWebPage(successfulUri.ToString(), cancellation.Token);
        await _client.Received(1).RetrieveWebPage(failedUri.ToString(), cancellation.Token);
        await _mapper.Received(1).MapPage(successfulUri, "page HTML", cancellation.Token);
        await _mapper.ReceivedWithAnyArgs(1).MapPage(default!, default!, default);
    }

    [Fact]
    public async Task ProcessAsync_ReturnsEachMappedPageWithItsOwnLinks()
    {
        var firstUri = new Uri("https://crawlme.monzo.com/first.html");
        var secondUri = new Uri("https://crawlme.monzo.com/second.html");
        var firstPage = new Page { Uri = firstUri, Links = ["https://crawlme.monzo.com/contact.html"] };
        var secondPage = new Page { Uri = secondUri, Links = ["https://crawlme.monzo.com/contact.html"] };
        _client.RetrieveWebPage(firstUri.ToString(), CancellationToken.None)
            .Returns(Task.FromResult("first HTML"));
        _client.RetrieveWebPage(secondUri.ToString(), CancellationToken.None)
            .Returns(Task.FromResult("second HTML"));
        _mapper.MapPage(firstUri, "first HTML", CancellationToken.None).Returns(Task.FromResult(firstPage));
        _mapper.MapPage(secondUri, "second HTML", CancellationToken.None).Returns(Task.FromResult(secondPage));

        var pages = await _processor.ProcessAsync([firstUri, secondUri], CancellationToken.None);

        pages.Should().HaveCount(2);
        pages.Should().Contain(page => ReferenceEquals(page, firstPage));
        pages.Should().Contain(page => ReferenceEquals(page, secondPage));
        await _mapper.Received(1).MapPage(firstUri, "first HTML", CancellationToken.None);
        await _mapper.Received(1).MapPage(secondUri, "second HTML", CancellationToken.None);
    }
}
