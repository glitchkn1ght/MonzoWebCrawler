using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;
using System.Net;

namespace MonzoWebCrawler.Clients;

public interface IPageClient
{
    Task<HtmlRequestResult> RetrieveWebPage(Uri uri, CancellationToken cancellationToken);
}

public class PageClient(ILogger<PageClient> logger, HttpClient client) : IPageClient
{
    public async Task<HtmlRequestResult> RetrieveWebPage(Uri uri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(uri, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.HtmlUnavailable(uri);
                return new HtmlRequestResult
                {
                    RequestedUri = uri,
                    StatusCode = response.StatusCode,
                    PageHtml = string.Empty
                };
            }

            return new HtmlRequestResult
            {
                RequestedUri = uri,
                StatusCode = response.StatusCode,
                PageHtml = await response.Content.ReadAsStringAsync(cancellationToken)
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }

        catch (Exception ex) 
        {
            logger.PageRequestFailed(ex, uri);
            return new HtmlRequestResult { RequestedUri = uri, StatusCode = HttpStatusCode.InternalServerError, PageHtml = string.Empty } ;
        }
    }
}
