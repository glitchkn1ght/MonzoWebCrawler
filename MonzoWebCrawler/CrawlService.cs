using AngleSharp.Html.Parser;
using MonzoWebCrawler.Clients;

namespace MonzoWebCrawler;

public class CrawlService(CrawlClient crawlClient)
{
    public async Task Crawl(Uri uri, CancellationToken cancellationToken)
    {
        var htmlResult =  await crawlClient.Crawl(uri.ToString(), cancellationToken);

        if (!htmlResult.IsSuccess)
        {
            //??
        }

        var parser = new HtmlParser();
        using var document = await parser.ParseDocumentAsync(htmlResult.Value!, cancellationToken);

        // Extract text
        string? title = document.QuerySelector("title")?.TextContent;
        string? heading = document.QuerySelector("h1")?.TextContent.Trim();

        Console.WriteLine(title);
        Console.WriteLine(heading);

        // Extract links
        foreach (var link in document.QuerySelectorAll("a[href]"))
        {
            string text = link.TextContent.Trim();
            string? href = link.GetAttribute("href");

            Console.WriteLine($"{text}: {href}");
        }


        Console.ReadLine();
        //parse
        //store pages that have been crawled

    }
}
