using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Output;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.Services;

//naming things is hard. 
public class CrawlService(
    ILogger<CrawlService> logger,
    IBatchProcessorService batchProcessor,
    IOptions<CrawlerOptions> options,
    IUriValidator uriValidator,
    CrawlState state,
    IPageProcessorService pageProcessor,
    ICrawlOutput output)
{
    public async Task Crawl(CancellationToken cancellationToken)
    {
        var startingUri = uriValidator.ValidateUri(options.Value.StartingUrl);

        if (startingUri == null)
        {
            throw new Exception($"Starting Uri is not valid {options.Value.StartingUrl}");
        }
        try
        {
            state.Pending.Enqueue(startingUri);
            state.Discovered.Add(startingUri);

            var batchSize = options.Value.BatchSize;

            while (state.Pending.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var batchOfUris = new HashSet<Uri>(batchSize);

                while (batchOfUris.Count < batchSize && state.Pending.Count > 0)
                {
                    batchOfUris.Add(state.Pending.Dequeue());
                }

                var pages = await batchProcessor.ProcessAsync(batchOfUris, cancellationToken);
                pageProcessor.ProcessPages(pages);
            }

            output.CrawlCompleted(state.Discovered.Count, state.Succeeded.Count, state.Failed.Count);
        }

        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.CancellationHasBeenRequested();
            throw;
        }
        catch (Exception ex)
        {
            logger.CrawlFailed(ex, startingUri);
            throw;
        }
    }
}
