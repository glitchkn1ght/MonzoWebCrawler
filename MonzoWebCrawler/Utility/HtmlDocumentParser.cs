using AngleSharp;
using AngleSharp.Dom;
using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Utility;

public interface IHtmlDocumentParser
{
    Task<IDocument> Parse(HtmlRequestResult pageRequestResult, CancellationToken cancellationToken);
}

public sealed class HtmlDocumentParser : IHtmlDocumentParser, IDisposable
{
    private readonly IBrowsingContext _context = BrowsingContext.New(Configuration.Default);
    private bool _disposed;

    public Task<IDocument> Parse(HtmlRequestResult pageRequestResult, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        // The caller owns the returned document; this parser owns its context.
        return _context.OpenAsync(
            request => request
                .Address(pageRequestResult.RequestedUri)
                .Content(pageRequestResult.PageHtml),
            cancellationToken);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _context.Dispose();
    }
}
