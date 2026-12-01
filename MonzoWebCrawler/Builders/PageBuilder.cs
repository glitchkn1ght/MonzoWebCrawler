using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Builders;

public class PageBuilder
{
    public async Task<Result<Page>> BuildPage(Uri uriVisited, string html, CancellationToken cancellationToken)
    {
        using var context = BrowsingContext.New(Configuration.Default);

        using var document = await context.OpenAsync(
            request => request
                .Address(uriVisited.ToString())
                .Content(html),
            cancellationToken);

        var parser = new HtmlParser();

        // Extract text
        string? title = document.QuerySelector("title")?.TextContent;
        string? heading = document.QuerySelector("h1")?.TextContent.Trim();

        Console.WriteLine($"Page Visited {title}");

        var linksOnCurrentPage = document.QuerySelectorAll<IHtmlAnchorElement>("a[href]");
        var uniqueLinks = linksOnCurrentPage.DistinctBy(x => x.Href).OrderBy(x => x.Href);

        var pageLinks = new HashSet<Uri>();

        foreach (var link in uniqueLinks)
        {
            var href = link.Href;
            Console.WriteLine($"\t {href}");

            //refactor this to reduce nesting.
            if (UriValidator.ValidateSubdomain(link.Host))
            {
                var uri = UriValidator.ValidateUri(href);

                if(uri != null)
                {
                    var added =  pageLinks.Add(uri);
                }

            }
        }

        Console.WriteLine("");

        //log number of links found for page

        return new Page
        {
            UrlVisited = uriVisited,
            Links = pageLinks
        };
    }
}