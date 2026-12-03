namespace MonzoWebCrawler.Contracts;

// Shared for the lifetime of one crawler application run.
public class CrawlState
{
    public Queue<Uri> Pending { get; } = new();

    public HashSet<Uri> Discovered { get; } = [];

    public HashSet<Uri> Succeeded { get; } = [];

    public HashSet<Uri> Failed { get; } = [];
}
