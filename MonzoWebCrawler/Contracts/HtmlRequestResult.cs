using System.Net;
namespace MonzoWebCrawler.Contracts;

public record HtmlRequestResult
{
    public required Uri RequestedUri { get; init; }

    public required HttpStatusCode StatusCode { get; init; }

    public required string PageHtml {  get; init; }
}
