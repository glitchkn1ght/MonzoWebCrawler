using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MonzoWebCrawler.Config;
using MonzoWebCrawler.Contracts;
using MonzoWebCrawler.Output;
using MonzoWebCrawler.Services;
using MonzoWebCrawler.Validation;

namespace MonzoWebCrawler.UnitTests.Services;

public class PageProcessorServiceTests
{
    private readonly CrawlState _state = new();
    private readonly ICrawlOutput _output = Substitute.For<ICrawlOutput>();
    private readonly PageProcessorService _processor;

    public PageProcessorServiceTests()
    {
        var validator = new UriValidator(NullLogger<UriValidator>.Instance,
            Options.Create(new UriValidatorOptions()),
            Options.Create(new CrawlerOptions { StartingUrl = "https://crawlme.monzo.com/" }));
        _processor = new PageProcessorService(validator, _state, _output);
    }

    [Fact]
    public void ProcessPages_RecordsSuccessfulPageAndQueuesOnlyNewValidLinks()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/");
        var contactUri = new Uri("https://crawlme.monzo.com/contact.html");
        var aboutUri = new Uri("https://crawlme.monzo.com/about.html");
        
        _state.Discovered.Add(pageUri);
        
        PageResult[] pages =
        [
            new()
            {
                RequestedUri = pageUri, IsSuccess = true,
                Links = [pageUri.ToString(), contactUri.ToString(), aboutUri.ToString(),
                    "https://example.com/", "mailto:hello@example.com", "not a URL"]
            }
        ];

        _processor.ProcessPages(pages);

        _state.Discovered.Should().BeEquivalentTo(new[] { pageUri, contactUri, aboutUri });
        _state.Succeeded.Should().ContainSingle().Which.Should().Be(pageUri);
        _state.Failed.Should().BeEmpty();
        _state.Pending.Should().BeEquivalentTo(new[] { contactUri, aboutUri });
        _output.Received(1).PageVisited(pageUri, pages[0].Links);
        _output.DidNotReceiveWithAnyArgs().PageFailed(default!, default!);
    }

    [Fact]
    public void ProcessPages_ProcessesEveryPageAndQueuesSharedLinksOnce()
    {
        var firstUri = new Uri("https://crawlme.monzo.com/first.html");
        var secondUri = new Uri("https://crawlme.monzo.com/second.html");
        var sharedUri = new Uri("https://crawlme.monzo.com/shared.html");
        var otherUri = new Uri("https://crawlme.monzo.com/other.html");
        
        _state.Discovered.UnionWith([firstUri, secondUri]);
        
        PageResult[] pages =
        [
            new() { RequestedUri = firstUri, IsSuccess = true, Links = [sharedUri.ToString()] },
            new() { RequestedUri = secondUri, IsSuccess = true, Links = [sharedUri.ToString(), otherUri.ToString()] }
        ];

        _processor.ProcessPages(pages);

        _state.Discovered.Should().BeEquivalentTo(new[] { firstUri, secondUri, sharedUri, otherUri });
        _state.Succeeded.Should().BeEquivalentTo(new[] { firstUri, secondUri });
        _state.Failed.Should().BeEmpty();
        _state.Pending.Should().BeEquivalentTo(new[] { sharedUri, otherUri });
        _output.Received(1).PageVisited(firstUri, pages[0].Links);
        _output.Received(1).PageVisited(secondUri, pages[1].Links);
    }

    [Fact]
    public void ProcessPages_RecordsFailuresWithoutFollowingTheirLinksAndContinuesProcessing()
    {
        var failedUri = new Uri("https://crawlme.monzo.com/private.html");
        var successfulUri = new Uri("https://crawlme.monzo.com/contact.html");
        var nextUri = new Uri("https://crawlme.monzo.com/about.html");
        PageResult[] pages =
        [
            new()
            {
                RequestedUri = failedUri, Error = Errors.NonSuccessCodeReceivedFromClient,
                Links = ["https://crawlme.monzo.com/ignored.html"]
            },
            new() { RequestedUri = successfulUri, IsSuccess = true, Links = [failedUri.ToString(), nextUri.ToString()] }
        ];

        _processor.ProcessPages(pages);

        _state.Discovered.Should().BeEquivalentTo(new[] { failedUri, successfulUri, nextUri });
        _state.Succeeded.Should().ContainSingle().Which.Should().Be(successfulUri);
        _state.Failed.Should().ContainSingle().Which.Should().Be(failedUri);
        _state.Pending.Should().ContainSingle().Which.Should().Be(nextUri);
        _output.Received(1).PageFailed(failedUri, Errors.NonSuccessCodeReceivedFromClient);
        _output.Received(1).PageVisited(successfulUri, pages[1].Links);
        _output.DidNotReceive().PageVisited(failedUri, Arg.Any<IReadOnlyCollection<string>>());
    }

    [Fact]
    public void ProcessPages_DoesNotEnqueueLinksAlreadyDiscoveredInSharedState()
    {
        var pageUri = new Uri("https://crawlme.monzo.com/");
        var knownUri = new Uri("https://crawlme.monzo.com/known.html");
        var failedUri = new Uri("https://crawlme.monzo.com/failed.html");
        
        _state.Discovered.UnionWith([knownUri, failedUri]);
        _state.Succeeded.Add(knownUri);
        _state.Failed.Add(failedUri);
        
        PageResult[] pages =
        [
            new() { RequestedUri = pageUri, IsSuccess = true, Links = [knownUri.ToString(), failedUri.ToString()] }
        ];

        _processor.ProcessPages(pages);

        _state.Pending.Should().BeEmpty();
        _state.Discovered.Should().BeEquivalentTo(new[] { pageUri, knownUri, failedUri });
        _state.Succeeded.Should().BeEquivalentTo(new[] { pageUri, knownUri });
        _state.Failed.Should().ContainSingle().Which.Should().Be(failedUri);
    }
}
