using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Utility;
using MonzoWebCrawler.Validation;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Services.AddOptions<CrawlerOptions>()
    .Bind(builder.Configuration.GetSection(CrawlerOptions.SectionName))
    .Validate(options => options.BatchSize > 0, "Crawler:BatchSize must be greater than zero.")
    .Validate(options => options.HttpTimeout > TimeSpan.Zero &&
        options.HttpTimeout <= TimeSpan.FromMilliseconds(int.MaxValue),
        "Crawler:HttpTimeout must be positive and within HttpClient's supported range.");

builder.Services.AddOptions<UriValidatorOptions>()
    .Bind(builder.Configuration.GetSection(UriValidatorOptions.SectionName))
    .Validate(options => options.AllowedSchemes is { Length: > 0 } &&
        options.AllowedSchemes.All(scheme => !string.IsNullOrWhiteSpace(scheme) && Uri.CheckSchemeName(scheme)),
        "UriValidation:AllowedSchemes must contain at least one valid URI scheme.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.AllowedHost) &&
        Uri.CheckHostName(options.AllowedHost) != UriHostNameType.Unknown,
        "UriValidation:AllowedHost must be a host name without a scheme or path.");

builder.Services.AddTransient<IUriValidator, UriValidator>();
builder.Services.AddTransient<CrawlService>();
builder.Services.AddTransient<IBatchProcessorService, BatchProcessorService>();
builder.Services.AddTransient<ILinkRetriever, LinkRetriever>();

builder.Services.AddHttpClient<ICrawlClient, CrawlClient>((services, client) =>
{
    client.Timeout = services.GetRequiredService<IOptions<CrawlerOptions>>().Value.HttpTimeout;
}); 

using var host = builder.Build();

var crawler = host.Services.GetRequiredService<CrawlService>();

CancellationTokenSource cts = new();

await crawler.Crawl(
    new Uri("https://crawlme.monzo.com/"), cts.Token);

//https://crawlme.monzo.com/contact.html