using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Utility;

public class PageMapperTests
{
    private readonly PageMapper _mapper;

    public PageMapperTests()
    {
        _mapper = new PageMapper(NullLogger<PageMapper>.Instance);
    }

    [Fact]
    public async Task MapPage_PreservesRequestedUriAndStatusAndReturnsDistinctResolvedLinks()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        var result = new PageRequestResult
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

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(pageUri);
        page.StatusCode.Should().Be(HttpStatusCode.OK);
        page.Links.Should().BeEquivalentTo(new[]
        {
            "https://crawlme.monzo.com/contact.html",
            "https://crawlme.monzo.com/guides/getting-started.html"
        });
    }

    [Fact]
    public async Task MapPage_ReturnsPageWithNoLinksWhenThereAreNoAnchors()
    {
        var result = new PageRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/about.html"),
            StatusCode = HttpStatusCode.OK,
            PageHtml = "<html><body>About us</body></html>"
        };

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(result.RequestedUri);
        page.StatusCode.Should().Be(HttpStatusCode.OK);
        page.Links.Should().BeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task MapPage_PreservesFailedRequestAndReturnsNoLinks(HttpStatusCode statusCode)
    {
        var result = new PageRequestResult
        {
            RequestedUri = new Uri("https://crawlme.monzo.com/private.html"), StatusCode = statusCode
        };

        var page = await _mapper.MapPage(result, CancellationToken.None);

        page.RequestedUri.Should().Be(result.RequestedUri);
        page.StatusCode.Should().Be(statusCode);
        page.Links.Should().BeEmpty();
    }
}
