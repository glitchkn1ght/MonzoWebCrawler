using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MonzoWebCrawler;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;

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

builder.Services.AddTransient<CrawlService>();
builder.Services.AddTransient<ICrawlBatchProcessor, CrawlBatchProcessor>();
builder.Services.AddTransient<ILinkRetriever, LinkRetriever>();

builder.Services.AddHttpClient<ICrawlClient, CrawlClient>((services, client) =>
{
    client.Timeout = services.GetRequiredService<IOptions<CrawlerOptions>>().Value.HttpTimeout;
}); 

using var host = builder.Build();

var crawler = host.Services.GetRequiredService<CrawlService>();

CancellationTokenSource cts = new CancellationTokenSource();

await crawler.Crawl(
    new Uri("https://crawlme.monzo.com/"), cts.Token);

//https://crawlme.monzo.com/contact.html