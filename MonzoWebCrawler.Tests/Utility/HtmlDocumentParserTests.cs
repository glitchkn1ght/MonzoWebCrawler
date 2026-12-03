using System.Net;
using AngleSharp.Html.Dom;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.UnitTests.Utility;

public class HtmlDocumentParserTests
{
    private readonly HtmlDocumentParser _parser = new();

    [Fact]
    public async Task Parse_ReturnsDocumentWithRequestedAddressAndHtmlContent()
    {
        var result = CreateResult("""
            <html>
                <head><title>Guides</title></head>
                <body><h1>Getting started</h1><p>Save &amp; spend</p></body>
            </html>
            """);

        using var document = await _parser.Parse(result, CancellationToken.None);

        document.Url.Should().Be(result.RequestedUri.ToString());
        document.Title.Should().Be("Guides");
        document.QuerySelector("h1")!.TextContent.Should().Be("Getting started");
        document.QuerySelector("p")!.TextContent.Should().Be("Save & spend");
    }

    [Theory]
    [InlineData("getting-started.html", "https://crawlme.monzo.com/guides/getting-started.html")]
    [InlineData("/contact.html", "https://crawlme.monzo.com/contact.html")]
    [InlineData("../about.html", "https://crawlme.monzo.com/about.html")]
    [InlineData("https://example.com/", "https://example.com/")]
    public async Task Parse_ResolvesLinksAgainstRequestedAddress(string href, string expectedUrl)
    {
        var result = CreateResult($"<a href=\"{href}\">Link</a>");

        using var document = await _parser.Parse(result, CancellationToken.None);

        var anchor = document.QuerySelector("a").Should().BeAssignableTo<IHtmlAnchorElement>().Subject;
        anchor.Href.Should().Be(expectedUrl);
    }

    [Fact]
    public async Task Parse_RespectsHtmlBaseAddress()
    {
        var result = CreateResult("""
            <html>
                <head><base href="https://crawlme.monzo.com/help/"></head>
                <body><a href="accounts.html">Accounts</a></body>
            </html>
            """);

        using var document = await _parser.Parse(result, CancellationToken.None);

        var anchor = document.QuerySelector("a").Should().BeAssignableTo<IHtmlAnchorElement>().Subject;
        anchor.Href.Should().Be("https://crawlme.monzo.com/help/accounts.html");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \r\n\t")]
    public async Task Parse_ReturnsDocumentWithoutLinksForEmptyOrWhitespaceHtml(string html)
    {
        using var document = await _parser.Parse(CreateResult(html), CancellationToken.None);

        document.Should().NotBeNull();
        document.QuerySelectorAll("a[href]").Should().BeEmpty();
    }

    [Fact]
    public async Task Parse_HandlesHtmlWithMissingClosingTags()
    {
        var result = CreateResult("<html><body><a href=\"/contact.html\">Contact");

        using var document = await _parser.Parse(result, CancellationToken.None);

        var anchor = document.QuerySelector("a").Should().BeAssignableTo<IHtmlAnchorElement>().Subject;
        anchor.TextContent.Should().Be("Contact");
        anchor.Href.Should().Be("https://crawlme.monzo.com/contact.html");
    }

    [Fact]
    public async Task Parse_PropagatesCallerCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Func<Task> act = () => _parser.Parse(CreateResult("<html></html>"), cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static HtmlRequestResult CreateResult(string html) => new()
    {
        RequestedUri = new Uri("https://crawlme.monzo.com/guides/index.html"),
        StatusCode = HttpStatusCode.OK,
        PageHtml = html
    };
}
