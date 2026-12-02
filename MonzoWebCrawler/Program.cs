using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Utility;
using MonzoWebCrawler.Validation;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.AddCrawlerLogging();

builder.Services.AddCrawlerOptions(builder.Configuration);
builder.Services.AddUriValidatorOptions(builder.Configuration);

builder.Services.AddTransient<IUriValidator, UriValidator>();
builder.Services.AddTransient<CrawlService>();
builder.Services.AddTransient<IBatchProcessorService, BatchProcessorService>();
builder.Services.AddTransient<ILinkRetriever, LinkRetriever>();

builder.Services.AddPageClient();

using var host = builder.Build();

var crawler = host.Services.GetRequiredService<CrawlService>();

CancellationTokenSource cts = new();

await crawler.Crawl(
    new Uri("https://crawlme.monzo.com/"), cts.Token);