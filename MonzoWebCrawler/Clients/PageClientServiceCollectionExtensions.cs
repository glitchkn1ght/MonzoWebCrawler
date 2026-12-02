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
        var builder = services.AddHttpClient<IPageClient, PageClient>()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AllowAutoRedirect = false
            });

        builder.AddStandardResilienceHandler().Configure((options, provider) =>
        {
            var timeout = provider.GetRequiredService<IOptions<CrawlerOptions>>().Value.HttpTimeout;
            options.TotalRequestTimeout.Timeout = timeout;
            options.AttemptTimeout.Timeout = timeout;
            options.Retry.ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>(exception =>
                    exception.StatusCode is null || IsRetryableStatusCode(exception.StatusCode.Value))
                .Handle<TimeoutRejectedException>()
                .HandleResult(response => IsRetryableStatusCode(response.StatusCode));
        });

        return builder;
    }

    private static bool IsRetryableStatusCode(HttpStatusCode statusCode)
        => statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
            || (int)statusCode is >= 500 and <= 599;
}
