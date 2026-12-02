using Microsoft.Extensions.Logging;

namespace MonzoWebCrawler.Clients;

public interface ICrawlClient
{
    Task<string> RetrieveWebPage(string uri, CancellationToken cancellationToken);
}

public class CrawlClient(ILogger<CrawlClient> logger, HttpClient client) : ICrawlClient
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
            logger.LogError("Exception thrown in Crawl Client {Ex}", ex);
            return string.Empty; 
        }
    }
}
