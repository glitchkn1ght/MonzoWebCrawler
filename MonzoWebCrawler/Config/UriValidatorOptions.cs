namespace MonzoWebCrawler.Config;

public record UriValidatorOptions
{
    public const string SectionName = "UriValidation";

    public string[] AllowedSchemes { get; set; } = [Uri.UriSchemeHttp, Uri.UriSchemeHttps];
}
