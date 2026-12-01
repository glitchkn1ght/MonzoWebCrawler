using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Contracts;
using System;
using System.Collections.Generic;
using System.Text;

namespace MonzoWebCrawler.Clients;

public class CrawlClient(ILogger<CrawlClient> logger, HttpClient client)
{

    public async Task<Result<string>> Crawl(string uri, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await client.GetAsync(uri, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                //add more error detail
                return new Error { Code = response.StatusCode.ToString(), Detail = "Request failed" };
            }

            return await response.Content.ReadAsStringAsync();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
    }
}
