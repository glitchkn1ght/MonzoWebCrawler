using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;

namespace MonzoWebCrawler;

public class CrawlBatchProcessor(
    CrawlClient crawlClient,
    LinkRetriever linkRetriever,
    ILogger<CrawlBatchProcessor> logger)
{
    public async Task<IReadOnlyList<IHtmlAnchorElement>> ProcessAsync(
        IEnumerable<Uri> urls,
        CancellationToken cancellationToken)
    {
        var tasks = urls.Select(async uri =>
        {
            var result = await crawlClient.Crawl(uri.ToString(), cancellationToken);
            return (Uri: uri, Result: result);
        }).ToArray();

        var responses = await Task.WhenAll(tasks);
        var links = new List<IHtmlAnchorElement>();

        foreach (var response in responses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!response.Result.IsSuccess)
            {
                logger.LogError("Could not retrieve HTML from {Uri}", response.Uri);
                continue;
            }

            var pageLinks = await linkRetriever.RetrievePageLinks(
                response.Uri, response.Result.Value, cancellationToken);

            links.AddRange(pageLinks);
        }

        return links;
    }
}
