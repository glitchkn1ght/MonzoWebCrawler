using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MonzoWebCrawler.Clients;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Logging;
using MonzoWebCrawler.Mappers;
using MonzoWebCrawler.Output;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Utility;
using MonzoWebCrawler.Validation;

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    Args = args,
    EnvironmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? Environments.Development,
    ContentRootPath = AppContext.BaseDirectory
});

builder.AddCrawlerLogging();

builder.Services.AddCrawlerOptions(builder.Configuration);
builder.Services.AddUriValidatorOptions(builder.Configuration);

builder.Services.AddTransient<IUriValidator, UriValidator>();
builder.Services.AddSingleton<CrawlState>();
builder.Services.AddSingleton<ICrawlOutput>(_ => new ConsoleCrawlOutput(Console.Out));
builder.Services.AddTransient<CrawlService>();
builder.Services.AddTransient<IBatchProcessorService, BatchProcessorService>();
builder.Services.AddTransient<IPageProcessorService, PageProcessorService>();
builder.Services.AddTransient<IPageResultMapper, PageResultMapper>();
builder.Services.AddTransient<IHtmlDocumentParser, HtmlDocumentParser>();

builder.Services.AddPageClient();

using var host = builder.Build();

await host.StartAsync();
try
{
    var crawler = host.Services.GetRequiredService<CrawlService>();
    var lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
    await crawler.Crawl(lifetime.ApplicationStopping);
}
finally
{
    await host.StopAsync();
}
