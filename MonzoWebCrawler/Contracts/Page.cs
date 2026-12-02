using AngleSharp.Html.Dom;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace MonzoWebCrawler.Contracts;

public class Page
{
    public Uri RequestedUri { get; set; }

    public HttpStatusCode StatusCode { get; set; }

    public HashSet<string> Links { get; set; } = new HashSet<string>();
}
