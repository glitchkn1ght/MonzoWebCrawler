using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Output;

public interface ICrawlOutput
{
    void PageVisited(Uri uri, IReadOnlyCollection<string> links);

    void PageFailed(Uri uri, Error error);

    void CrawlCompleted(int discovered, int succeeded, int failed);
}

public class ConsoleCrawlOutput(TextWriter writer) : ICrawlOutput
{
    public void PageVisited(Uri uri, IReadOnlyCollection<string> links)
    {
        writer.WriteLine($"RequestedUri visited: {uri} has {links.Count} distinct links:");
        foreach (var link in links)
        {
            writer.WriteLine($"\t {link}");
        }
    }

    public void PageFailed(Uri uri, Error error)
    {
        writer.WriteLine($"RequestedUri visited {uri} resulted in an Error: code {error.Code}, detail {error.Detail} ");
    }

    public void CrawlCompleted(int discovered, int succeeded, int failed)
    {
        writer.WriteLine("Results complete");
        writer.WriteLine($"Found {discovered} distinct pages overall.");
        writer.WriteLine($"Successfully retrieve html from {succeeded} of these pages.");
        writer.WriteLine($"Failed to retrieve html from {failed} of these pages.");
    }
}
