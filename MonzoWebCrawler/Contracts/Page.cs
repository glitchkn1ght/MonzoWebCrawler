using System;
using System.Collections.Generic;
using System.Text;

namespace MonzoWebCrawler.Contracts;

public record Page
{
    public required Uri UrlVisited { get; init; }
    public required HashSet<Uri> Links { get; init; }
}
