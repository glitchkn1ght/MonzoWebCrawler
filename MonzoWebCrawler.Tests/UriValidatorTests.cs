using MonzoWebCrawler.Validator;

namespace MonzoWebCrawler.Tests;

public class UriValidatorTests
{
    [Theory]
    [InlineData("http://crawlme.monzo.com/")]
    [InlineData("https://crawlme.monzo.com/contact.html")]
    public void ValidateUri_AcceptsAbsoluteHttpUrls(string input)
    {
        var result = UriValidator.ValidateUri(input);

        Assert.Equal(new Uri(input), result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a URL")]
    [InlineData("/contact.html")]
    [InlineData("ftp://crawlme.monzo.com/file.txt")]
    [InlineData("mailto:hello@example.com")]
    public void ValidateUri_RejectsInvalidOrUnsupportedUrls(string input)
    {
        var result = UriValidator.ValidateUri(input);

        Assert.Null(result);
    }
}
