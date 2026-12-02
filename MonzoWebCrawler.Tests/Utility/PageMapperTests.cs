using Microsoft.Extensions.Logging.Abstractions;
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
    public async Task MapPage_PreservesVisitedUriAndReturnsDistinctResolvedLinks()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        const string html = """
            <html>
                <head><title>Guides</title></head>
                <body>
                    <a href="getting-started.html">Getting started</a>
                    <a href="/contact.html">Contact</a>
                    <a href="https://crawlme.monzo.com/contact.html">Contact again</a>
                    <a>No destination</a>
                </body>
            </html>
            """;

        var page = await _mapper.MapPage(pageUri, html, CancellationToken.None);

        page.Uri.Should().Be(pageUri);
        page.Links.Select(link => link.Href).Should().BeEquivalentTo(new[]
        {
            "https://crawlme.monzo.com/contact.html",
            "https://crawlme.monzo.com/guides/getting-started.html"
        });
    }

    [Fact]
    public async Task MapPage_ReturnsPageWithNoLinksWhenThereAreNoAnchors()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/about.html");

        var page = await _mapper.MapPage(
            pageUri, "<html><body>About us</body></html>", CancellationToken.None);

        page.Uri.Should().Be(pageUri);
        page.Links.Should().BeEmpty();
    }
}
