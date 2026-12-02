using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MonzoWebCrawler.Config;

public static class OptionsServiceCollectionExtensions
{
    public static IServiceCollection AddCrawlerOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<CrawlerOptions>()
            .Bind(configuration.GetSection(CrawlerOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.StartingUrl),
                "Crawler:StartingUrl must not be empty.")
            
            .Validate(options => options.BatchSize > 0, "Crawler:BatchSize must be greater than zero.")
            
            .Validate(options => options.HttpTimeout >= TimeSpan.FromMilliseconds(100) &&
                options.HttpTimeout <= TimeSpan.FromSeconds(10),
                "Crawler:HttpTimeout must be between 100 milliseconds and 10 seconds");

        return services;
    }

    public static IServiceCollection AddUriValidatorOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<UriValidatorOptions>()
            .Bind(configuration.GetSection(UriValidatorOptions.SectionName))
            
            .Validate(options => options.AllowedSchemes is { Length: > 0 } &&
                options.AllowedSchemes.All(scheme => !string.IsNullOrWhiteSpace(scheme) && Uri.CheckSchemeName(scheme)),
                "UriValidation:AllowedSchemes must contain at least one valid URI scheme.")
            
            .Validate(options => !string.IsNullOrWhiteSpace(options.AllowedHost) &&
                Uri.CheckHostName(options.AllowedHost) != UriHostNameType.Unknown,
                "UriValidation:AllowedHost must be a host name without a scheme or path.");

        return services;
    }
}
