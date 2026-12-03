using System.Net;
namespace MonzoWebCrawler.Contracts;

public record PageResult
{
    public required Uri RequestedUri { get; init; }

    public bool IsSuccess { get; init; }

    public Error? Error { get; init; } = null;

    public required HashSet<string> Links { get; init; }
}
