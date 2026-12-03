using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Validation;

public class UriValidatorTests
{
    private readonly IOptions<UriValidatorOptions> _options;
    private UriValidator Validator => new(NullLogger<UriValidator>.Instance, _options, _crawlerOptions);
    private readonly IOptions<CrawlerOptions> _crawlerOptions;

    public UriValidatorTests()
    {
        _options = Substitute.For<IOptions<UriValidatorOptions>>();
        _options.Value.Returns(new UriValidatorOptions());
        _crawlerOptions = Substitute.For<IOptions<CrawlerOptions>>();
        _crawlerOptions.Value.Returns(new CrawlerOptions { StartingUrl = "https://crawlme.monzo.com/" });
    }

    [Theory]
    [InlineData("http://crawlme.monzo.com/")]
    [InlineData("https://crawlme.monzo.com/contact.html")]
    public void ValidateUri_AcceptsAbsoluteHttpUrlsOnAllowedHost(string input)
    {
        var result = Validator.ValidateUri(input);

        result.Should().Be(new Uri(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a URL")]
    [InlineData("/contact.html")]
    [InlineData("ftp://crawlme.monzo.com/file.txt")]
    [InlineData("mailto:hello@example.com")]
    public void ValidateUri_RejectsInvalidOrUnsupportedUrls(string input)
    {
        var result = Validator.ValidateUri(input);

        result.Should().BeNull();
    }

    [Theory]
    [InlineData("https://example.com/page", true)]
    [InlineData("http://example.com/page", false)]
    [InlineData("ftp://example.com/file", false)]
    public void ValidateUri_UsesConfiguredSchemes(string input, bool expectedAllowed)
    {
        _options.Value.Returns(_options.Value with { AllowedSchemes = ["HTTPS"] });
        _crawlerOptions.Value.Returns(new CrawlerOptions { StartingUrl = "https://example.com/guides/" });

        var result = Validator.ValidateUri(input);

        (result is not null).Should().Be(expectedAllowed);
    }

    [Theory]
    [InlineData("https://docs.example.com/", true)]
    [InlineData("https://docs.example.com/other-path", true)]
    [InlineData("https://DOCS.EXAMPLE.COM/", true)]
    [InlineData("https://crawlme.monzo.com/", false)]
    [InlineData("https://example.com/", false)]
    [InlineData("https://child.docs.example.com/", false)]
    [InlineData("https://docs.example.com.other.com/", false)]
    [InlineData("", false)]
    public void ValidateUri_UsesExactHostFromStartingUrl(string input, bool expectedAllowed)
    {
        _crawlerOptions.Value.Returns(new CrawlerOptions { StartingUrl = "https://docs.example.com/guides/index.html" });

        var result = Validator.ValidateUri(input);

        (result is not null).Should().Be(expectedAllowed);
    }

    [Theory]
    [InlineData("https://crawlme.monzo.com/page", true)]
    [InlineData("https://CRAWLME.MONZO.COM/page", true)]
    [InlineData("https://monzo.com/", false)]
    [InlineData("https://community.monzo.com/", false)]
    [InlineData("https://facebook.com/", false)]
    [InlineData("https://child.crawlme.monzo.com/", false)]
    [InlineData("https://crawlme.monzo.com.other.com/", false)]
    [InlineData("https://crawlme.monzo.com@other.com/", false)]
    public void ValidateUri_RestrictsCrawlToStartingSubdomain(string input, bool expectedAllowed)
    {
        var result = Validator.ValidateUri(input);

        (result is not null).Should().Be(expectedAllowed);
    }

}
