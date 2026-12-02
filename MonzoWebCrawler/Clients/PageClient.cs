using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;

namespace MonzoWebCrawler.Clients;

public interface IPageClient
{
    Task<string> RetrieveWebPage(string uri, CancellationToken cancellationToken);
}

public class PageClient(ILogger<PageClient> logger, HttpClient client) : IPageClient
{
    public async Task<string> RetrieveWebPage(string uri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(uri, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                //add more error detail
                return string.Empty;
            }

            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }

        catch (Exception ex) 
        {
            logger.PageRequestFailed(ex, uri);
            return string.Empty; 
        }
    }
}
