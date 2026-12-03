using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.Services;

public interface IPageProcessorService
{
    void ProcessPages(PageResult[] pages);
}

public class PageProcessorService(IUriValidator uriValidator, CrawlState state) : IPageProcessorService
{
    public void ProcessPages(PageResult[] pages)
    {
        foreach (var page in pages) 
        {
            if (page.IsSuccess) 
            {
                Console.WriteLine($"RequestedUri visited: {page.RequestedUri} has {page.Links.Count} distinct links:");
                state.Discovered.Add(page.RequestedUri);
                state.Succeeded.Add(page.RequestedUri);
                ProcessLinks(page.Links);
            }

            else
            {
                Console.WriteLine($"RequestedUri visted {page.RequestedUri} resulted in an Error: code {page.Error!.Code}, detail {page.Error.Detail} ");
                state.Discovered.Add(page.RequestedUri);
                state.Failed.Add(page.RequestedUri);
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

            if ((uri != null) && (!state.Discovered.Contains(uri)))
            {
                state.Discovered.Add(uri);
                state.Pending.Enqueue(uri);
            }
        }
    }
}
