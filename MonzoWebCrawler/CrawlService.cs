using AngleSharp.Html.Dom;
using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;
using System.Collections;

namespace MonzoWebCrawler;

//naming things is hard. 
public class CrawlService(ILogger<CrawlService> logger, CrawlClient crawlClient, LinkRetriever linkRetriever)
{
    Queue<Uri> pending = new Queue<Uri>();
    HashSet<Uri> Discovered = new HashSet<Uri>();

    public async Task Crawl(Uri startingUri, CancellationToken cancellationToken)
    {
        try
        {
            pending.Enqueue(startingUri);

            Discovered.Add(startingUri);

            while(pending.Count > 0)
            {
                var current = pending.Dequeue();

                var htmlResult = await crawlClient.Crawl(current.ToString(), cancellationToken);

                if (!htmlResult.IsSuccess)
                {
                    logger.LogError("Could not retrieve html from uri supplied {uri}", current);
                    continue;
                }

                var pageLinks = await linkRetriever.RetrievePageLinks(current, htmlResult.Value, cancellationToken);

                ProcessLinks(pageLinks);
            }
            Console.WriteLine($"Found {Discovered.Count} distinct pages");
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

    public void ProcessLinks(IEnumerable<IHtmlAnchorElement> uniqueLinks)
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
