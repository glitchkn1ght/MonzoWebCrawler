using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using Polly;
using Polly.Timeout;

namespace MonzoWebCrawler.Clients;

public static class PageClientServiceCollectionExtensions
{
    public static IHttpClientBuilder AddPageClient(this IServiceCollection services)
    {
        var builder = services.AddHttpClient<IPageClient, PageClient>((provider, client) =>
        {
            // Retain the configured overall deadline, including retries and response buffering.
            client.Timeout = provider.GetRequiredService<IOptions<CrawlerOptions>>().Value.HttpTimeout;
        });

        builder.AddStandardResilienceHandler(options =>
        {
            options.Retry.ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>(exception =>
                    exception.StatusCode is null || IsRetryableStatusCode(exception.StatusCode.Value))
                .Handle<TimeoutRejectedException>()
                .HandleResult(response => IsRetryableStatusCode(response.StatusCode));

            options.Retry.DisableForUnsafeHttpMethods();
        });

        return builder;
    }

    private static bool IsRetryableStatusCode(HttpStatusCode statusCode)
        => statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
            || (int)statusCode is >= 500 and <= 599;
}
