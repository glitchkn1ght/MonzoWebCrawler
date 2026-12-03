using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.Mappers;

public interface IPageResultMapper
{
    public Task<PageResult> MapPage(
        HtmlRequestResult pageRequestResult, CancellationToken cancellationToken);
}

public class PageResultMapper(ILogger<PageResultMapper> logger, IHtmlDocumentParser htmlDocumentParser) : IPageResultMapper
{
    public async Task<PageResult> MapPage(HtmlRequestResult htmlResult, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(htmlResult.PageHtml))
        {
            if(htmlResult.StatusCode == System.Net.HttpStatusCode.OK ||
               htmlResult.StatusCode == System.Net.HttpStatusCode.NoContent)
            {
                return new PageResult
                {
                    RequestedUri = htmlResult.RequestedUri,
                    IsSuccess = true,
                    Links = []
                };
            }

            return new PageResult
            {
                RequestedUri = htmlResult.RequestedUri,
                IsSuccess = false,
                Error = Errors.NonSuccessCodeReceivedFromClient,
                Links = []
            };
        }
        
        var document = await htmlDocumentParser.Parse(htmlResult, cancellationToken);

        if (document == null)
        {
            //log could not parse page.
            return new PageResult
            {
                RequestedUri = htmlResult.RequestedUri, 
                IsSuccess = false,
                Error = Errors.CouldNotParseHtml,
                Links = []
            };
        }

        var linksOnPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnPage
            .OrderBy(x => x.Href)
            .Select(x => x.Href)
            .ToHashSet();

        logger.LinksFound(uniqueLinks.Count, htmlResult.RequestedUri);

        return new PageResult
        {
            RequestedUri = htmlResult.RequestedUri,
            IsSuccess = true,
            Links = uniqueLinks
        };
    }
}