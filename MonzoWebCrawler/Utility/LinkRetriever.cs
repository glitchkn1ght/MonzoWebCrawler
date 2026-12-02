using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;

namespace MonzoWebCrawler.Utility;

public interface ILinkRetriever
{
    Task<HashSet<IHtmlAnchorElement>> RetrievePageLinks(
        Uri uriVisited, string html, CancellationToken cancellationToken);
}

public class LinkRetriever(ILogger<LinkRetriever> logger) : ILinkRetriever
{
    public async Task<HashSet<IHtmlAnchorElement>> RetrievePageLinks(Uri uriVisited, string html, CancellationToken cancellationToken)
    {
        using var context = BrowsingContext.New(Configuration.Default);

        using var document = await context.OpenAsync(
            request => request
                .Address(uriVisited.ToString())
                .Content(html),
            cancellationToken);

        string? title = document.QuerySelector("title")?.TextContent;
        Console.WriteLine($"Page Visited: {title}");

        var linksOnCurrentPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnCurrentPage
            .DistinctBy(x => x.Href)
            .OrderBy(x => x.Href)
            .ToHashSet();

        logger.LinksFound(uniqueLinks.Count, title);

        return uniqueLinks;
    }
}