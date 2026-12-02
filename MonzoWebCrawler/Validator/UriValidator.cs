using MonzoWebCrawler.Contracts;

namespace MonzoWebCrawler.Validator;

public static class UriValidator
{
    public static Uri? ValidateUri(string input)
    {
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri))
        {
            //log could not create uri
            return null;
        }

        //configurable??
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            //log scheme
            return null; ;
        }

        return uri;
    }

    public static bool ValidateSubdomain(string host)
    {
        //remember to make this configurable
        if (host == "crawlme.monzo.com")
        {
            return true;
        }

        return false;
    }
}
