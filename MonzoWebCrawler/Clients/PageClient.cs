using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;
using System.Net;

namespace MonzoWebCrawler.Clients;

public interface IPageClient
{
    Task<PageRequestResult> RetrieveWebPage(Uri uri, CancellationToken cancellationToken);
}

public class PageClient(ILogger<PageClient> logger, HttpClient client) : IPageClient
{
    public async Task<PageRequestResult> RetrieveWebPage(Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(uri, cancellationToken);

            var result = new PageRequestResult
            {
                RequestedUri = uri,
                StatusCode = response.StatusCode,
            };

            if (!response.IsSuccessStatusCode)
            {
                //add more error detail
                logger.HtmlUnavailable(uri);
                result.PageHtml = string.Empty;
            }
            else
            {
                result.PageHtml = await response.Content.ReadAsStringAsync(cancellationToken);
            }

            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }

        catch (Exception ex) 
        {
            logger.PageRequestFailed(ex, uri);
            return new PageRequestResult { RequestedUri = uri, StatusCode = HttpStatusCode.InternalServerError, PageHtml = string.Empty } ;
        }
    }
}
