using System.Net;
using AngleSharp;
using AngleSharp.Dom;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Mappers;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Mappers;

public class PageResultMapperTests
{
    private readonly PageResultMapper _mapper;
    private readonly IHtmlDocumentParser _parser;

    public PageResultMapperTests()
    {
        _parser = Substitute.For<IHtmlDocumentParser>();
        _mapper = new PageResultMapper(NullLogger<PageResultMapper>.Instance, _parser);
    }

    [Fact]
    public async Task MapPage_ReturnsSuccessfulPageWithDistinctResolvedLinks()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var result = new HtmlRequestResult
        {
            RequestedUri = pageUri,
            StatusCode = HttpStatusCode.OK,
            PageHtml = """
                <html>
                    <head><title>Guides</title></head>
                    <body>
                        <a href="getting-started.html">Getting started</a>
                        <a href="/contact.html">Contact</a>
                        <a href="https://crawlme.monzo.com/contact.html">Contact again</a>
                        <a>No destination</a>
                    </body>
                </html>
                """
        };

        using var context = BrowsingContext.New(Configuration.Default);
        using var document = await context.OpenAsync(request => request
            .Address(result.RequestedUri).Content(result.PageHtml));
        _parser.Parse(result, CancellationToken.None).Returns(Task.FromResult(document));

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(pageUri);
        page.IsSuccess.Should().BeTrue();
        page.Error.Should().BeNull();
        await _parser.Received(1).Parse(result, CancellationToken.None);
        page.Links.Should().BeEquivalentTo(new[]
        {
            "https://crawlme.monzo.com/contact.html",
            "https://crawlme.monzo.com/guides/getting-started.html"
        });
    }

    [Fact]
    public async Task MapPage_ReturnsPageWithNoLinksWhenThereAreNoAnchors()
    {
        var result = new HtmlRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/about.html"),
            StatusCode = HttpStatusCode.OK,
            PageHtml = "<html><body>About us</body></html>"
        };

        using var context = BrowsingContext.New(Configuration.Default);
        using var document = await context.OpenAsync(request => request
            .Address(result.RequestedUri).Content(result.PageHtml));
        _parser.Parse(result, CancellationToken.None).Returns(Task.FromResult(document));

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(result.RequestedUri);
        page.IsSuccess.Should().BeTrue();
        page.Error.Should().BeNull();
        await _parser.Received(1).Parse(result, CancellationToken.None);
        page.Links.Should().BeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task MapPage_ReturnsClientErrorWithoutParsingWhenResponseHasNoHtml(HttpStatusCode statusCode)
    {
        var result = new HtmlRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/private.html"), 
            StatusCode = statusCode,
            PageHtml = string.Empty
        };

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(result.RequestedUri);
        page.IsSuccess.Should().BeFalse();
        page.Error.Should().Be(Errors.NonSuccessCodeReceivedFromClient);
        await _parser.DidNotReceiveWithAnyArgs().Parse(default!, default);
        page.Links.Should().BeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "")]
    [InlineData(HttpStatusCode.OK, " ")]
    [InlineData(HttpStatusCode.OK, "\r\n\t")]
    [InlineData(HttpStatusCode.NoContent, "")]
    public async Task MapPage_ReturnsSuccessWithoutParsingWhenSuccessfulResponseHasNoHtml(
        HttpStatusCode statusCode, string html)
    {
        var result = new HtmlRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/"),
            StatusCode = statusCode,
            PageHtml = html
        };

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(result.RequestedUri);
        page.IsSuccess.Should().BeTrue();
        page.Error.Should().BeNull();
        page.Links.Should().BeEmpty();
        await _parser.DidNotReceiveWithAnyArgs().Parse(default!, default);
    }

    [Fact]
    public async Task MapPage_ReturnsParseErrorWhenParserReturnsNoDocument()
    {
        var result = new HtmlRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/"),
            StatusCode = HttpStatusCode.OK,
            PageHtml = "<html></html>"
        };
        using var cancellation = new CancellationTokenSource();
        _parser.Parse(result, cancellation.Token).Returns(Task.FromResult<IDocument>(null!));

        var page = await _mapper.MapPage(result, cancellation.Token);

        page.RequestedUri.Should().Be(result.RequestedUri);
        page.IsSuccess.Should().BeFalse();
        page.Error.Should().Be(Errors.CouldNotParseHtml);
        page.Links.Should().BeEmpty();
        await _parser.Received(1).Parse(result, cancellation.Token);
    }

    [Fact]
    public async Task MapPage_PropagatesParserCancellation()
    {
        var result = new HtmlRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/"),
            StatusCode = HttpStatusCode.OK,
            PageHtml = "<html></html>"
        };
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _parser.Parse(result, cancellation.Token)
            .Returns(Task.FromCanceled<IDocument>(cancellation.Token));

        Func<Task> act = () => _mapper.MapPage(result, cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }
}
