using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Validator;

namespace MonzoWebCrawler;

//naming things is hard. 
public class CrawlService(
    ILogger<CrawlService> logger,
    ICrawlBatchProcessor batchProcessor,
    IOptions<CrawlerOptions> options)
{
    Queue<Uri> pending = new Queue<Uri>();
    HashSet<Uri> Discovered = [];

    public async Task Crawl(Uri startingUri, CancellationToken cancellationToken)
    {
        try
        {
            pending.Enqueue(startingUri);
            Discovered.Add(startingUri);

            var batchSize = options.Value.BatchSize;

            while (pending.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var batch = new List<Uri>(batchSize);

                while (batch.Count < batchSize && pending.Count > 0)
                {
                    batch.Add(pending.Dequeue());
                }

                var links = await batchProcessor.ProcessAsync(batch, cancellationToken);
                ProcessLinks(links);
            }
            Console.WriteLine($"Found {Discovered.Count} distinct pages");
            Console.WriteLine("Results complete");
        }

        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "RetrieveWebPage failed");
            throw;
        }
    }

    private void ProcessLinks(HashSet<IHtmlAnchorElement> uniqueLinks)
    {
        foreach (var link in uniqueLinks)
        {
            var href = link.Href;
            Console.WriteLine($"\t {href}");

            //refactor this to reduce nesting.
            if (UriValidator.ValidateSubdomain(link.Host))
            {
                var uri = UriValidator.ValidateUri(href);

                if ((uri != null) && (!Discovered.Contains(uri)))
                {
                    Discovered.Add(uri);
                    pending.Enqueue(uri);
                }
            }
        }
    }
}
