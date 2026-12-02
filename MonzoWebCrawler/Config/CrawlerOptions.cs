namespace MonzoWebCrawler.Config;

public record CrawlerOptions
{
    public const string SectionName = "Crawler";

    public string StartingUrl { get; init; } = string.Empty;

    public int BatchSize { get; init; } = 4;

    public TimeSpan HttpTimeout { get; init; } = TimeSpan.FromSeconds(10);
}
