using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.Services;

//naming things is hard. 
public class CrawlService(
    ILogger<CrawlService> logger,
    IBatchProcessorService batchProcessor,
    IOptions<CrawlerOptions> options,
    IUriValidator uriValidator)
{
    private readonly Queue<Uri> pending = new Queue<Uri>();
    private readonly HashSet<Uri> Discovered = [];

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

                var pages = await batchProcessor.ProcessAsync(batch, cancellationToken);
                ProcessPages(pages);
            }
            Console.WriteLine($"Found {Discovered.Count} distinct pages overall. ");
            Console.WriteLine("Results complete");
            Console.ReadLine();
        }

        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.CrawlFailed(ex, startingUri);
            throw;
        }
    }

    private void ProcessPages(HashSet<Page> pages)
    {
        foreach (var page in pages) 
        {
            Console.WriteLine($"Uri visited: {page.Uri} has {page.Links.Count} distinct links:");

            ProcessLinks(page.Links);
        }

        Console.WriteLine("---------------------------------------------------------");
        Console.WriteLine("---------------------------------------------------------");
    }

    private void ProcessLinks(HashSet<IHtmlAnchorElement> pageLinks)
    {
        foreach (var link in pageLinks)
        {
            var href = link.Href;
            Console.WriteLine($"\t {href}");

            //refactor this to reduce nesting.
            if (uriValidator.ValidateSubdomain(link.Host))
            {
                var uri = uriValidator.ValidateUri(href);

                if ((uri != null) && (!Discovered.Contains(uri)))
                {
                    Discovered.Add(uri);
                    pending.Enqueue(uri);
                }
            }
        }
    }
}
