using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MonzoWebCrawler.Config;

public static class OptionsExtensions
{
    public static IServiceCollection AddCrawlerOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<CrawlerOptions>()
            .Bind(configuration.GetSection(CrawlerOptions.SectionName))
            .Validate<IOptions<UriValidatorOptions>>((options, uriOptions) =>
                Uri.TryCreate(options.StartingUrl, UriKind.Absolute, out var uri)
                && !string.IsNullOrEmpty(uri.Host)
                && uriOptions.Value.AllowedSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase),
                "Crawler:StartingUrl must be an absolute URL with a host and an allowed scheme.")
            
            .Validate(options => options.BatchSize > 0, "Crawler:BatchSize must be greater than zero.")
            
            .Validate(options => options.HttpTimeout >= TimeSpan.FromMilliseconds(100) &&
                options.HttpTimeout <= TimeSpan.FromSeconds(10),
                "Crawler:HttpTimeout must be between 100 milliseconds and 10 seconds")
            .ValidateOnStart();

        return services;
    }

    public static IServiceCollection AddUriValidatorOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<UriValidatorOptions>()
            .Configure(options =>
            {
                options.AllowedSchemes = configuration.GetSection(UriValidatorOptions.SectionName)
                    .GetSection(nameof(UriValidatorOptions.AllowedSchemes)).Get<string[]>()
                    ?? options.AllowedSchemes;
            })
            
            .Validate(options => options.AllowedSchemes is { Length: > 0 } &&
                options.AllowedSchemes.All(scheme => !string.IsNullOrWhiteSpace(scheme) && Uri.CheckSchemeName(scheme)),
                "UriValidation:AllowedSchemes must contain at least one valid URI scheme.")
            .ValidateOnStart();

        return services;
    }
}
