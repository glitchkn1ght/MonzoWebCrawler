using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;

namespace MonzoWebCrawler.Utility;

public interface IPageMapper
{
    public Task<Page> MapPage(
        PageRequestResult pageRequestResult, CancellationToken cancellationToken);
}

public class PageMapper(ILogger<PageMapper> logger) : IPageMapper
{
    public async Task<Page> MapPage(PageRequestResult pageRequestResult, CancellationToken cancellationToken)
    {
        using var context = BrowsingContext.New(Configuration.Default);

        using var document = await context.OpenAsync(
            request => request
                .Address(pageRequestResult.RequestedUri)
                .Content(pageRequestResult.PageHtml),
            cancellationToken);

        var linksOnPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnPage
            .DistinctBy(x => x.Href)
            .OrderBy(x => x.Href)
            .Select(x => x.Href)
            .ToHashSet();

        logger.LinksFound(uniqueLinks.Count, pageRequestResult.RequestedUri);

        return new Page
        {
            RequestedUri = pageRequestResult.RequestedUri,
            StatusCode = pageRequestResult.StatusCode,
            Links = uniqueLinks
        };
    }
}