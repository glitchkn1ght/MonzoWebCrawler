using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Validation;
using System.Net;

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
    private readonly HashSet<Uri> Failed = [];
    private readonly HashSet<Uri> Succeeded = [];

    public async Task Crawl(CancellationToken cancellationToken)
    {
        var startingUri = uriValidator.ValidateUri(options.Value.StartingUrl);

        if (startingUri == null)
        {
            throw new Exception($"Starting Uri is not valid {options.Value.StartingUrl}");
        }
        try
        {
            pending.Enqueue(startingUri);
            Discovered.Add(startingUri);

            var batchSize = options.Value.BatchSize;

            while (pending.Count > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var batchOfUris = new HashSet<Uri>(batchSize);

                while (batchOfUris.Count < batchSize && pending.Count > 0)
                {
                    batchOfUris.Add(pending.Dequeue());
                }

                var pages = await batchProcessor.ProcessAsync(batchOfUris, cancellationToken);
                ProcessPages(pages);
            }

            Console.WriteLine("Results complete");
            Console.WriteLine($"Found {Discovered.Count} distinct pages overall.");
            Console.WriteLine($"Sucessfully retrieve html from {Succeeded.Count} of thse pages.");
            Console.WriteLine($"Failed to retrieve html from {Failed.Count} of thse pages.");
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
            if(page.StatusCode == HttpStatusCode.OK || page.StatusCode == HttpStatusCode.NoContent) 
            {
                Console.WriteLine($"RequestedUri visited: {page.RequestedUri} has {page.Links.Count} distinct links:");
                Discovered.Add(page.RequestedUri);
                Succeeded.Add(page.RequestedUri);
                ProcessLinks(page.Links);
            }

            else
            {
                Console.WriteLine($"RequestedUri visted {page.RequestedUri} returned non success code {page.StatusCode} when visited");
                Discovered.Add(page.RequestedUri);
                Failed.Add(page.RequestedUri);
            }
        }

        Console.WriteLine("---------------------------------------------------------");
        Console.WriteLine("---------------------------------------------------------");
    }

    private void ProcessLinks(HashSet<string> pageLinks)
    {
        foreach (var link in pageLinks)
        {
            Console.WriteLine($"\t {link}");

            var uri = uriValidator.ValidateUri(link);

            if ((uri != null) && (!Discovered.Contains(uri)))
            {
                Discovered.Add(uri);
                pending.Enqueue(uri);
            }
        }
    }
}