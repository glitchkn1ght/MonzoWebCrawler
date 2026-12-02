namespace MonzoWebCrawler.Config;

public record UriValidatorOptions
{
    public const string SectionName = "UriValidation";

    public string[] AllowedSchemes { get; init; } = [Uri.UriSchemeHttp, Uri.UriSchemeHttps];

    public string AllowedHost { get; init; } = "crawlme.monzo.com";
}
