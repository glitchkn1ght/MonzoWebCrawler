using Microsoft.Extensions.Logging;

namespace MonzoWebCrawler.Logging;

internal static partial class CrawlerLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Error,
        Message = "Could not create URI for input {Input}")]
    public static partial void InvalidUri(this ILogger logger, string input);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Information,
        Message = "Encountered unsupported scheme {Scheme} for URI {Uri}")]
    public static partial void UnsupportedScheme(this ILogger logger, string scheme, Uri uri);

    [LoggerMessage(EventId = 2001, Level = LogLevel.Error,
        Message = "Failed to retrieve page {Uri}")]
    public static partial void PageRequestFailed(this ILogger logger, Exception exception, string uri);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Error,
        Message = "Could not retrieve HTML from {Uri}")]
    public static partial void HtmlUnavailable(this ILogger logger, Uri uri);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Information,
        Message = "Found {Count} unique links on page {Title}")]
    public static partial void LinksFound(this ILogger logger, int count, string? title);

    [LoggerMessage(EventId = 5003, Level = LogLevel.Error,
        Message = "Crawl starting at {StartingUri} failed")]
    public static partial void CrawlFailed(this ILogger logger, Exception exception, Uri startingUri);

}
