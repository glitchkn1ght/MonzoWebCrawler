using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Utility;
using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Services;

public interface IBatchProcessorService
{
    Task<HashSet<Page>> ProcessAsync(
        HashSet<Uri> urls, CancellationToken cancellationToken);
}

public class BatchProcessorService(
    IPageClient crawlClient,
    IPageMapper pageMapper,
    ILogger<BatchProcessorService> logger) : IBatchProcessorService
{
    public async Task<HashSet<Page>> ProcessAsync(
        HashSet<Uri> urisToCrawl,
        CancellationToken cancellationToken)
    {
        var tasks = urisToCrawl.Select(async uri =>
        {
            var result = await crawlClient.RetrieveWebPage(uri, cancellationToken);
            return result;
        }).ToArray();

        var responses = await Task.WhenAll(tasks);
        List<Page> pages = new List<Page>();

        foreach (var response in responses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var page = await pageMapper.MapPage(response, cancellationToken);
            
            pages.Add(page);
        }

        return pages.ToHashSet();
    }
}
