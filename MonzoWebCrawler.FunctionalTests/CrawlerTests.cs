using System.Diagnostics;
using System.Net;
using MonzoWebCrawler.Services;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace MonzoWebCrawler.FunctionalTests;

public class CrawlerTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GivenMultipleBatches_ThenCrawlerDiscoversRelativeLinks(int batchSize)
    {
        var serverUri = new Uri(_server.Urls[0]);
        var otherHost = serverUri.Host == "localhost" ? "127.0.0.1" : "localhost";
        var externalUrl = new UriBuilder(serverUri) { Host = otherHost, Path = "/external" }.Uri;
        
        GivenHtml("/", $"""
            <a href='/guides/index.html'>Guides</a>
            <a href='/about'>About</a>
            <a href='{_server.Urls[0]}/about'>About again</a>
            <a href='/'>Home</a>
            <a href='{externalUrl}'>Other host</a>
            <a href='mailto:hello@example.com'>Email</a>
            """);
        
        GivenHtml("/guides/index.html", """
            <a href='getting-started.html'>Getting started</a>
            <a href='/about'>About</a>
            """);
        
        GivenHtml("/guides/getting-started.html", "<a href='/'>Home</a>");
        GivenHtml("/about", "<a href='/guides/index.html'>Guides</a>");
        GivenHtml("/external", "<html><body>Other host</body></html>");

        var output = await RunCrawler(batchSize);

        AssertSummary(output, discovered: 4, succeeded: 4, failed: 0);
        foreach (var path in new[] { "/", "/guides/index.html", "/about", "/guides/getting-started.html" })
        {
            _server.FindLogEntries(Request.Create().WithPath(path).UsingGet()).Should().ContainSingle();
        }
        _server.FindLogEntries(Request.Create().WithPath("/external").UsingGet()).Should().BeEmpty();
        _server.LogEntries.Should().HaveCount(4);
        var startingUri = new Uri($"{_server.Urls[0]}/");
        var guidesUri = new Uri(startingUri, "guides/index.html");
        var aboutUri = new Uri(startingUri, "about");
        var childUri = new Uri(startingUri, "guides/getting-started.html");
        
        // Check links within the page block without depending on HashSet enumeration order.
        var guidesLinks = output.Split(Environment.NewLine)
            .SkipWhile(line => line != $"RequestedUri visited: {guidesUri} has 2 distinct links:")
            .Skip(1)
            .TakeWhile(line => line.StartsWith("\t "));
        guidesLinks.Should().BeEquivalentTo(new[] { $"\t {aboutUri}", $"\t {childUri}" });
        
        output.Should().Contain(
            $"RequestedUri visited: {childUri} has 1 distinct links:{Environment.NewLine}" +
            $"\t {startingUri}{Environment.NewLine}");
        output.Should().Contain($"\t {externalUrl}{Environment.NewLine}");
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task GivenUnusableReponse_ThenCrawlContinues(HttpStatusCode status)
    {
        GivenHtml("/", "<a href='/unavailable'>Unavailable</a><a href='/healthy'>Healthy</a>");
        _server.Given(Request.Create().WithPath("/unavailable").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(status)
                .WithHeader("Content-Type", "text/html")
                .WithBody("<a href='/ignored'>Ignore</a>"));
        
        GivenHtml("/healthy", "<a href='/leaf'>Leaf</a><a href='/unavailable'>Unavailable</a>");
        GivenHtml("/leaf", "<html><body>Leaf</body></html>");
        GivenHtml("/ignored", "<html><body>Must not be crawled</body></html>");

        var output = await RunCrawler();

        AssertSummary(output, discovered: 4, succeeded: 3, failed: 1);
        output.Should().Contain($"RequestedUri visited {_server.Urls[0]}/unavailable resulted in an Error:");
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "")]
    [InlineData(HttpStatusCode.OK, " \r\n\t")]
    [InlineData(HttpStatusCode.NoContent, "")]
    public async Task GivenEmptySuccessfulReponse_ThenPageIsRecordedAsSuccess(HttpStatusCode status, string body)
    {
        GivenHtml("/", "<a href='/empty'>Empty</a><a href='/healthy'>Healthy</a>");
       
        _server.Given(Request.Create().WithPath("/empty").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(status)
                .WithHeader("Content-Type", "text/html").WithBody(body));
        
        GivenHtml("/healthy", "<a href='/leaf'>Leaf</a><a href='/empty'>Empty again</a>");
        GivenHtml("/leaf", "<html><body>Leaf</body></html>");

        var output = await RunCrawler();

        AssertSummary(output, discovered: 4, succeeded: 4, failed: 0);
    }

    private void GivenHtml(string path, string html) =>
        _server.Given(Request.Create().WithPath(path).UsingGet())
            .RespondWith(Response.Create().WithStatusCode(HttpStatusCode.OK)
                .WithHeader("Content-Type", "text/html").WithBody(html));

    private static void AssertSummary(string output, int discovered, int succeeded, int failed)
    {
        output.Should().Contain("Results complete")
            .And.Contain($"Found {discovered} distinct pages overall.")
            .And.Contain($"Successfully retrieve html from {succeeded} of these pages.")
            .And.Contain($"Failed to retrieve html from {failed} of these pages.");
    }

    private async Task<string> RunCrawler(int batchSize = 2)
    {
        var startInfo = ConfigureProcessStartInfo(batchSize);
        
        using var process = Process.Start(startInfo)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw new TimeoutException($"Crawler did not finish within 30 seconds.\n{await stdout}\n{await stderr}");
        }

        var output = await stdout;
        var error = await stderr;
        process.ExitCode.Should().Be(0, $"crawler should exit successfully.\n{output}\n{error}");
        return output;
    }

    private ProcessStartInfo ConfigureProcessStartInfo(int batchSize)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var testAssembly = typeof(CrawlerTests).Assembly.Location;
        startInfo.ArgumentList.Add("exec");
        startInfo.ArgumentList.Add("--depsfile");
        startInfo.ArgumentList.Add(Path.ChangeExtension(testAssembly, ".deps.json"));
        startInfo.ArgumentList.Add("--runtimeconfig");
        startInfo.ArgumentList.Add(Path.ChangeExtension(testAssembly, ".runtimeconfig.json"));

        startInfo.ArgumentList.Add(typeof(CrawlService).Assembly.Location);
        startInfo.ArgumentList.Add($"--Crawler:StartingUrl={_server.Urls[0]}/");
        startInfo.ArgumentList.Add($"--Crawler:BatchSize={batchSize}");
        startInfo.ArgumentList.Add("--Serilog:MinimumLevel:Default=Fatal");

        startInfo.Environment["DOTNET_ENVIRONMENT"] = "Production";

        return startInfo;
    }

    public void Dispose() => _server.Dispose();
}
