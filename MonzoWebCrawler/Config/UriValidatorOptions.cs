namespace MonzoWebCrawler.Config;

public class UriValidatorOptions
{
    public const string SectionName = "UriValidation";

    public string[] AllowedSchemes { get; set; } = [Uri.UriSchemeHttp, Uri.UriSchemeHttps];

    public string AllowedHost { get; set; } = "crawlme.monzo.com";
}
