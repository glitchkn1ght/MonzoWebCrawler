using Microsoft.Extensions.Logging;
using MonzoWebCrawler.Logging;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;

namespace MonzoWebCrawler.Validation;

public interface IUriValidator
{
    Uri? ValidateUri(string input);

    bool ValidateSubdomain(string host);
}

public class UriValidator(
    ILogger<UriValidator> logger,
    IOptions<UriValidatorOptions> options) : IUriValidator
{
    public Uri? ValidateUri(string input)
    {
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri))
        {
            logger.InvalidUri(input);
            return null;
        }

        if (!options.Value.AllowedSchemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase))
        {
            logger.UnsupportedScheme(uri.Scheme, uri);
            return null;
        }

        return uri;
    }

    public bool ValidateSubdomain(string host)
        => string.Equals(host, options.Value.AllowedHost, StringComparison.OrdinalIgnoreCase);
}
