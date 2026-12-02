using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Builders;

public class LinkRetriever(ILogger<LinkRetriever> logger)
{
    public async Task<IEnumerable<IHtmlAnchorElement>> RetrieveLinks(Uri uriVisited, string html, CancellationToken cancellationToken)
    {
        using var context = BrowsingContext.New(Configuration.Default);

        using var document = await context.OpenAsync(
            request => request
                .Address(uriVisited.ToString())
                .Content(html),
            cancellationToken);

        string? title = document.QuerySelector("title")?.TextContent;
        Console.WriteLine($"Page Visited {title}");

        var linksOnCurrentPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnCurrentPage.DistinctBy(x => x.Href).OrderBy(x => x.Href);

        return uniqueLinks;
    }
}