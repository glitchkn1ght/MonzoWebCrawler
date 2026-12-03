using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;

namespace MonzoWebCrawler.UnitTests.Config;

public class OptionsExtensionsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("not a URL")]
    [InlineData("/relative/path")]
    [InlineData("https://")]
    [InlineData("mailto:hello@example.com")]
    [InlineData("file:///tmp/page.html")]
    [InlineData("ftp://crawlme.monzo.com/file")]
    public async Task StartAsync_RejectsInvalidStartingUrlBeforeOptionsAreResolved(string startingUrl)
    {
        using var host = CreateHost(startingUrl);

        Func<Task> act = () => host.StartAsync();

        await act.Should().ThrowAsync<OptionsValidationException>()
            .Where(exception => exception.Failures.Contains(
                "Crawler:StartingUrl must be an absolute URL with a host and an allowed scheme."));
    }

    [Theory]
    [InlineData("http://crawlme.monzo.com/")]
    [InlineData("https://docs.example.com/guides/")]
    [InlineData("HTTPS://DOCS.EXAMPLE.COM/guides/")]
    public async Task StartAsync_AcceptsAbsoluteStartingUrlOnAnyHost(string startingUrl)
    {
        using var host = CreateHost(startingUrl);

        await host.StartAsync();
        await host.StopAsync();
    }

    [Fact]
    public async Task StartAsync_RejectsStartingUrlWithSchemeExcludedByConfiguration()
    {
        using var host = CreateHost("http://crawlme.monzo.com/", "https");

        Func<Task> act = () => host.StartAsync();

        await act.Should().ThrowAsync<OptionsValidationException>()
            .Where(exception => exception.Failures.Any(failure => failure.Contains("Crawler:StartingUrl")));
    }

    private static IHost CreateHost(string startingUrl, string? allowedScheme = null)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            DisableDefaults = true
        });
        builder.Logging.ClearProviders();
        var settings = new Dictionary<string, string?> { ["Crawler:StartingUrl"] = startingUrl };
        if (allowedScheme is not null)
        {
            settings["UriValidation:AllowedSchemes:0"] = allowedScheme;
        }
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddCrawlerOptions(builder.Configuration);
        builder.Services.AddUriValidatorOptions(builder.Configuration);
        return builder.Build();
    }
}
