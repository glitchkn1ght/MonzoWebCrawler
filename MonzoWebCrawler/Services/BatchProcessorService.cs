using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Utility;

namespace MonzoWebCrawler.Services;

public interface IBatchProcessorService
{
    Task<HashSet<Page>> ProcessAsync(
        IEnumerable<Uri> urls, CancellationToken cancellationToken);
}

public class BatchProcessorService(
    IPageClient crawlClient,
    IPageMapper pageMapper,
    ILogger<BatchProcessorService> logger) : IBatchProcessorService
{
    public async Task<HashSet<Page>> ProcessAsync(
        IEnumerable<Uri> urls,
        CancellationToken cancellationToken)
    {
        var tasks = urls.Select(async uri =>
        {
            var result = await crawlClient.RetrieveWebPage(uri.ToString(), cancellationToken);
            return (Uri: uri, Result: result);
        }).ToArray();

        var responses = await Task.WhenAll(tasks);
        List<Page> pages = new List<Page>();

        foreach (var response in responses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (response.Result == string.Empty)
            {
                logger.HtmlUnavailable(response.Uri);
                continue;
            }

            var page = await pageMapper.MapPage(
                response.Uri, response.Result, cancellationToken);
            
            pages.Add(page);
        }

        return pages.ToHashSet();
    }
}
