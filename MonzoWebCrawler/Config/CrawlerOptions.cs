namespace MonzoWebCrawler.Config;

public class CrawlerOptions
{
    public const string SectionName = "Crawler";

    public int BatchSize { get; set; } = 4;

    public TimeSpan HttpTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
