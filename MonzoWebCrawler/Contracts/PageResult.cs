using System.Net;
namespace MonzoWebCrawler.Contracts;

public class PageResult
{
    public required Uri RequestedUri { get; set; }

    public bool IsSuccess { get; set; }

    public Error? Error { get; set; } = null;

    public HashSet<string> Links { get; set; } = new HashSet<string>();
}
