using AngleSharp.Html.Dom;
using System;
using System.Collections.Generic;
using System.Text;

namespace MonzoWebCrawler;

public class Page
{
    public Uri Uri { get; set; }

    public HashSet<string> Links { get; set; } = new HashSet<string>();
}
