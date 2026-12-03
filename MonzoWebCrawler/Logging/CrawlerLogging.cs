using Microsoft.Extensions.Logging;

namespace MonzoWebCrawler.Logging;

internal static partial class CrawlerLogging
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Error,
        Message = "Could not create URI for input {Input}")]
    public static partial void InvalidUri(this ILogger logger, string input);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Error,
    Message = "Supplied uri host {Host} does not match allowed subdomain {AllowedSubDomain}")]
    public static partial void InvalidSubdomain(this ILogger logger, string host, string allowedSubDomain);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Information,
        Message = "Encountered unsupported scheme {Scheme} for URI {RequestedUri}")]
    public static partial void UnsupportedScheme(this ILogger logger, string scheme, Uri requestedUri);

    [LoggerMessage(EventId = 2001, Level = LogLevel.Error,
        Message = "Failed to retrieve page {RequestedUri}")]
    public static partial void PageRequestFailed(this ILogger logger, Exception exception, Uri requestedUri);

    [LoggerMessage(EventId = 3001, Level = LogLevel.Error,
        Message = "Could not retrieve HTML from {RequestedUri}")]
    public static partial void HtmlUnavailable(this ILogger logger, Uri requestedUri);

    [LoggerMessage(EventId = 4001, Level = LogLevel.Error,
        Message = "Could not parse HTML from {RequestedUri}")]
    public static partial void HtmlParsingFailed(this ILogger logger, Uri requestedUri);

    [LoggerMessage(EventId = 4002, Level = LogLevel.Information,
        Message = "Found {Count} unique links on page {RequestedUri}")]
    public static partial void LinksFound(this ILogger logger, int count, Uri requestedUri);

    [LoggerMessage(EventId = 5003, Level = LogLevel.Error,
        Message = "Crawl starting at {StartingUri} failed")]
    public static partial void CrawlFailed(this ILogger logger, Exception exception, Uri startingUri);

    [LoggerMessage(EventId = 5004, Level = LogLevel.Warning,
    Message = "Cancellation has been requested")]
    public static partial void CancellationHasBeenRequested(this ILogger logger);
}
