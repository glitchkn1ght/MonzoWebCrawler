using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;
using System.Collections;

namespace MonzoWebCrawler;

//naming things is hard. 
public class CrawlService(ILogger<CrawlService> logger, CrawlClient crawlClient, PageBuilder pageBuilder)
{
    public async Task Crawl(Uri startingUri, CancellationToken cancellationToken)
    {
        try
        {
            var pending = new Queue<Uri>();
            pending.Enqueue(startingUri);

            HashSet<Uri> discovered = new HashSet<Uri>();
            discovered.Add(startingUri);

            while(pending.Count > 0)
            {
                var current = pending.Dequeue();

                var htmlResult = await crawlClient.Crawl(current.ToString(), cancellationToken);

                if (!htmlResult.IsSuccess)
                {
                    logger.LogInformation("Could not retrieve html from startingUri supplied {startingUri}", startingUri);
                    continue;
                }

                var results = await pageBuilder.BuildPage(startingUri, htmlResult.Value, cancellationToken);

                foreach (var link in results.Value!.Links)
                {
                    if (!discovered.Contains(link))
                    {
                        discovered.Add(link);
                        pending.Enqueue(link);
                    }
                }
            }
            Console.WriteLine($"Found {discovered.Count} distinct pages");
            Console.WriteLine("Results complete");
        }

        catch (Exception ex)
        {
            //log
            //??
        }
        Console.ReadLine();
        //parse
        //store pages that have been crawled
    }
}
