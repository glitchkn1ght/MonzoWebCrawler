using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;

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
            options.Retry.DisableForUnsafeHttpMethods();
        });

        return builder;
    }
}
