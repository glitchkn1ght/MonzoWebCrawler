using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;

namespace MonzoWebCrawler;

public interface ICrawlBatchProcessor
{
    Task<HashSet<IHtmlAnchorElement>> ProcessAsync(
        IEnumerable<Uri> urls, CancellationToken cancellationToken);
}

public class CrawlBatchProcessor(
    ICrawlClient crawlClient,
    ILinkRetriever linkRetriever,
    ILogger<CrawlBatchProcessor> logger) : ICrawlBatchProcessor
{
    public async Task<HashSet<IHtmlAnchorElement>> ProcessAsync(
        IEnumerable<Uri> urls,
        CancellationToken cancellationToken)
    {
        var tasks = urls.Select(async uri =>
        {
            var result = await crawlClient.RetrieveWebPage(uri.ToString(), cancellationToken);
            return (Uri: uri, Result: result);
        }).ToArray();

        var responses = await Task.WhenAll(tasks);
        var links = new List<IHtmlAnchorElement>();

        foreach (var response in responses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (response.Result == string.Empty)
            {
                logger.LogError("Could not retrieve HTML from {Uri}", response.Uri);
                continue;
            }

            var pageLinks = await linkRetriever.RetrievePageLinks(
                response.Uri, response.Result, cancellationToken);

            links.AddRange(pageLinks);
        }

        return links.ToHashSet();
    }
}
