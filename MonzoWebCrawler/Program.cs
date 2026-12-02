using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MonzoWebCrawler;
using MonzoWebCrawler.Builders;
using MonzoWebCrawler.Clients;

var builder = Host.CreateApplicationBuilder();

builder.Services.AddTransient<CrawlService>();
builder.Services.AddTransient<ICrawlBatchProcessor, CrawlBatchProcessor>();
builder.Services.AddTransient<ILinkRetriever, LinkRetriever>();

builder.Services.AddHttpClient<ICrawlClient, CrawlClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
}); 

using var host = builder.Build();

var crawler = host.Services.GetRequiredService<CrawlService>();

CancellationTokenSource cts = new CancellationTokenSource();

await crawler.Crawl(
    new Uri("https://crawlme.monzo.com/"), cts.Token);

//https://crawlme.monzo.com/contact.html