using System.Net;
namespace MonzoWebCrawler.Contracts;

public class HtmlRequestResult
{
    public required Uri RequestedUri { get; set; }

    public HttpStatusCode StatusCode { get; set; }

    public string PageHtml {  get; set; } = string.Empty;
}
