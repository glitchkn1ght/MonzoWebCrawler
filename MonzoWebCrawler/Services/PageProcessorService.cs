using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Output;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.Services;

public interface IPageProcessorService
{
    void ProcessPages(PageResult[] pages);
}

public class PageProcessorService(
    IUriValidator uriValidator,
    CrawlState state,
    ICrawlOutput output) : IPageProcessorService
{
    public void ProcessPages(PageResult[] pages)
    {
        foreach (var page in pages) 
        {
            if (page.IsSuccess) 
            {
                output.PageVisited(page.RequestedUri, page.Links);
                state.Discovered.Add(page.RequestedUri);
                state.Succeeded.Add(page.RequestedUri);
                ProcessLinks(page.Links);
            }

            else
            {
                output.PageFailed(page.RequestedUri, page.Error!);
                state.Discovered.Add(page.RequestedUri);
                state.Failed.Add(page.RequestedUri);
            }
        }

    }

    private void ProcessLinks(HashSet<string> pageLinks)
    {
        foreach (var link in pageLinks)
        {
            var uri = uriValidator.ValidateUri(link);

            if ((uri != null) && (!state.Discovered.Contains(uri)))
            {
                state.Discovered.Add(uri);
                state.Pending.Enqueue(uri);
            }
        }
    }
}
