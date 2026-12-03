using AngleSharp;
using AngleSharp.Dom;
using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Utility;

public interface IHtmlDocumentParser
{
    Task<IDocument> Parse(HtmlRequestResult pageRequestResult, CancellationToken cancellationToken);
}

public class HtmlDocumentParser : IHtmlDocumentParser
{
    public async Task<IDocument> Parse(HtmlRequestResult pageRequestResult, CancellationToken cancellationToken)
    {
        using var context = BrowsingContext.New(Configuration.Default);

        using var document = await context.OpenAsync(
            request => request
                .Address(pageRequestResult.RequestedUri)
                .Content(pageRequestResult.PageHtml),
            cancellationToken);

        return document;
    }
}