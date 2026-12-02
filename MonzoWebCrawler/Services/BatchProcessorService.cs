using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.Services;

public interface IBatchProcessorService
{
    Task<HashSet<IHtmlAnchorElement>> ProcessAsync(
        IEnumerable<Uri> urls, CancellationToken cancellationToken);
}

public class BatchProcessorService(
    ICrawlClient crawlClient,
    ILinkRetriever linkRetriever,
    ILogger<BatchProcessorService> logger) : IBatchProcessorService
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

        return [.. links];
    }
}
