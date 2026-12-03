using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Output;

namespace MonzoWebCrawler.UnitTests.Output;

public class ConsoleCrawlOutputTests
{
    [Fact]
    public void PageVisited_PrintsPageAndEveryLinkIncludingExternalLinks()
    {
        using var writer = new StringWriter();
        var output = new ConsoleCrawlOutput(writer);
        var uri = new Uri("https://crawlme.monzo.com/");
        string[] links = ["https://crawlme.monzo.com/about", "https://example.com/"];

        output.PageVisited(uri, links);

        writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Should().Equal(
                $"RequestedUri visited: {uri} has 2 distinct links:",
                $"\t {links[0]}",
                $"\t {links[1]}");
    }

    [Fact]
    public void PageVisited_PrintsPageWhenItHasNoLinks()
    {
        using var writer = new StringWriter();
        var output = new ConsoleCrawlOutput(writer);
        var uri = new Uri("https://crawlme.monzo.com/empty");

        output.PageVisited(uri, []);

        writer.ToString().Should().Be(
            $"RequestedUri visited: {uri} has 0 distinct links:{Environment.NewLine}");
    }

    [Fact]
    public void PageFailed_PrintsUriAndErrorDetails()
    {
        using var writer = new StringWriter();
        var output = new ConsoleCrawlOutput(writer);
        var uri = new Uri("https://crawlme.monzo.com/missing");
        var error = new Error { Code = 101, Detail = "Page unavailable" };

        output.PageFailed(uri, error);

        writer.ToString().Should().Contain(uri.ToString())
            .And.Contain("code 101, detail Page unavailable");
    }

    [Fact]
    public void CrawlCompleted_PrintsFinalCounts()
    {
        using var writer = new StringWriter();
        var output = new ConsoleCrawlOutput(writer);

        output.CrawlCompleted(5, 3, 2);

        writer.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Should().Equal(
                "Results complete",
                "Found 5 distinct pages overall.",
                "Successfully retrieve html from 3 of these pages.",
                "Failed to retrieve html from 2 of these pages.");
    }
}
