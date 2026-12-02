using Microsoft.Extensions.Logging.Abstractions;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Utility;

public class LinkRetrieverTests
{
    private readonly LinkRetriever _retriever;

    public LinkRetrieverTests()
    {
        _retriever = new LinkRetriever(NullLogger<LinkRetriever>.Instance);
    }

    [Fact]
    public async Task RetrievePageLinks_ResolvesLinksAgainstCurrentPageAndIgnoresAnchorsWithoutHref()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/guides/index.html");
        const string html = """
            <html>
                <head><title>Guides</title></head>
                <body>
                    <a href="getting-started.html">Getting started</a>
                    <a href="/contact.html">Contact</a>
                    <a>No destination</a>
                </body>
            </html>
            """;

        var links = await _retriever.RetrievePageLinks(
            pageUri, html, CancellationToken.None);

        var actualUrls = links.Select(link => link.Href).OrderBy(url => url).ToArray();
        string[] expectedUrls =
        [
            "https://crawlme.monzo.com/contact.html",
            "https://crawlme.monzo.com/guides/getting-started.html"
        ];

        actualUrls.Should().Equal(expectedUrls);
    }
}
