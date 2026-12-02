using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;

namespace MonzoWebCrawler.Builders;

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
        Console.WriteLine($"Page Visited {title}");

        var linksOnCurrentPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnCurrentPage.OrderBy(x => x.Href).ToHashSet();

        logger.LogInformation("Found {N} unique links on page {Title}", uniqueLinks.Count, title);

        return uniqueLinks;
    }
}