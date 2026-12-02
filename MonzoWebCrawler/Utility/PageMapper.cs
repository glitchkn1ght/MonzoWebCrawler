using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;

namespace MonzoWebCrawler.Utility;

public interface IPageMapper
{
    public Task<Page> MapPage(
        Uri uriVisited, string html, CancellationToken cancellationToken);
}

public class PageMapper(ILogger<PageMapper> logger) : IPageMapper
{
    public async Task<Page> MapPage(Uri uriVisited, string html, CancellationToken cancellationToken)
    {
        using var context = BrowsingContext.New(Configuration.Default);

        using var document = await context.OpenAsync(
            request => request
                .Address(uriVisited.ToString())
                .Content(html),
            cancellationToken);

        var linksOnCurrentPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnCurrentPage
            .DistinctBy(x => x.Href)
            .OrderBy(x => x.Href)
            .Select(x => x.Href)
            .ToHashSet();

        logger.LinksFound(uniqueLinks.Count, uriVisited);

        return new Page
        {
            Uri = uriVisited,
            Links = uniqueLinks
        };
    }
}