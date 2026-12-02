using System.Net;
namespace MonzoWebCrawler.Contracts;

public class PageRequestResult
{
    public Uri RequestedUri { get; set; }

    public HttpStatusCode StatusCode { get; set; }

    public string PageHtml {  get; set; } = string.Empty;

}
