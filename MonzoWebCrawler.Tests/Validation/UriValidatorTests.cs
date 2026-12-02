using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Validation;

public class UriValidatorTests
{
    private readonly IOptions<UriValidatorOptions> _options;
    private readonly UriValidator _validator;

    public UriValidatorTests()
    {
        _options = Substitute.For<IOptions<UriValidatorOptions>>();
        _options.Value.Returns(new UriValidatorOptions());
        _validator = new UriValidator(NullLogger<UriValidator>.Instance, _options);
    }

    [Theory]
    [InlineData("http://crawlme.monzo.com/")]
    [InlineData("https://crawlme.monzo.com/contact.html")]
    public void ValidateUri_AcceptsAbsoluteHttpUrlsOnAllowedHost(string input)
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
        _options.Value.Returns(_options.Value with { AllowedHost = "example.com", AllowedSchemes = ["HTTPS"] });

        var result = _validator.ValidateUri(input);

        (result is not null).Should().Be(expectedAllowed);
    }

    [Theory]
    [InlineData("https://docs.example.com/", true)]
    [InlineData("https://DOCS.EXAMPLE.COM/", true)]
    [InlineData("https://crawlme.monzo.com/", false)]
    [InlineData("https://example.com/", false)]
    [InlineData("https://child.docs.example.com/", false)]
    [InlineData("https://docs.example.com.other.com/", false)]
    [InlineData("", false)]
    public void ValidateUri_UsesConfiguredExactHost(string input, bool expectedAllowed)
    {
        _options.Value.Returns(_options.Value with { AllowedHost = "docs.example.com" });

        var result = _validator.ValidateUri(input);

        (result is not null).Should().Be(expectedAllowed);
    }
}
