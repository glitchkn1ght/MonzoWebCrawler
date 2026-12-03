using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Mappers;

namespace MonzoWebCrawler.Services;

public interface IBatchProcessorService
{
    Task<PageResult[]> ProcessAsync(
        HashSet<Uri> urls, CancellationToken cancellationToken);
}

public class BatchProcessorService(
    IPageClient crawlClient,
    IPageResultMapper pageMapper,
    ILogger<BatchProcessorService> logger) : IBatchProcessorService
{
    public async Task<PageResult[]> ProcessAsync(
        HashSet<Uri> urisToCrawl,
        CancellationToken cancellationToken)
    {
        var tasks = urisToCrawl.Select(async uri =>
        {
            var result = await crawlClient.RetrieveWebPage(uri, cancellationToken);
            return result;
        }).ToArray();

        var responses = await Task.WhenAll(tasks);
        List<PageResult> pages = new List<PageResult>();

        foreach (var response in responses)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var page = await pageMapper.MapPage(response, cancellationToken);
            
            pages.Add(page);
        }

        return pages.ToArray();
    }
}
