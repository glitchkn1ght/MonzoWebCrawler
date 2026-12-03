using System.Net;
namespace MonzoWebCrawler.Contracts;

public class HtmlRequestResult
{
    public Uri RequestedUri { get; set; }

    public HttpStatusCode StatusCode { get; set; }

    public string PageHtml {  get; set; } = string.Empty;
}
