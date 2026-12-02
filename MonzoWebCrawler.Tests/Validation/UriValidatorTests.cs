using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Validation;

public class UriValidatorTests
{
    private readonly UriValidatorOptions _options;
    private readonly UriValidator _validator;

    public UriValidatorTests()
    {
        _options = new UriValidatorOptions();
        _validator = new UriValidator(NullLogger<UriValidator>.Instance, Options.Create(_options));
    }

    [Theory]
    [InlineData("http://crawlme.monzo.com/")]
    [InlineData("https://crawlme.monzo.com/contact.html")]
    public void ValidateUri_AcceptsAbsoluteHttpUrls(string input)
    {
        var result = _validator.ValidateUri(input);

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
        var result = _validator.ValidateUri(input);

        result.Should().BeNull();
    }

    [Theory]
    [InlineData("https://example.com/page", true)]
    [InlineData("http://example.com/page", false)]
    [InlineData("ftp://example.com/file", false)]
    public void ValidateUri_UsesConfiguredSchemes(string input, bool expectedAllowed)
    {
        _options.AllowedSchemes = ["HTTPS"];

        var result = _validator.ValidateUri(input);

        (result is not null).Should().Be(expectedAllowed);
    }

    [Theory]
    [InlineData("docs.example.com", true)]
    [InlineData("DOCS.EXAMPLE.COM", true)]
    [InlineData("crawlme.monzo.com", false)]
    [InlineData("example.com", false)]
    [InlineData("child.docs.example.com", false)]
    [InlineData("docs.example.com.other.com", false)]
    [InlineData("", false)]
    public void ValidateSubdomain_UsesConfiguredExactHost(string host, bool expectedAllowed)
    {
        _options.AllowedHost = "docs.example.com";

        _validator.ValidateSubdomain(host).Should().Be(expectedAllowed);
    }
}
