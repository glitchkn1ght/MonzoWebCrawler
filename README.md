# MonzoWebCrawler

## Design Choices

- As i have not built anything similar i went with Anglesharp for html parsing as it's the most recommended library in .NET and i only needed quite basic functionality from it. 
- I'm using microsofts recommend approach for high performance [logging](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging) as it's best practice. However i know concurrency and Http requests are likely to be the actual bottlenecks here.
- In the case of receiving a redirect i am just returning the status code and not automatically following it. This at least prevents redirects 
out of the allowed subdomain which would skip the validation check. It is not ideal behaviour but a compromise given the limited time of the exercise.
 There is a lot more that could be done with concurrency in order increase performance. I did experiment with using .NET [Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) to achieve this but decided to abandon that approach for reasons of time and having limited experience with them.

## Assumptions

- Given the spec is quite brief I have made a few assumptions about intended behaviour, however if this was a regular piece of work i would see clarification from product/other developers as appropriate.
- I thought we wouldn't want duplicate links displayed per page as i couldn't see any value in doing so. E.g. if '/about' appears in a pages links twice i only display it once. 
- I did check crawlme.monzo.com for a robots.txt but I think it doesn't have one. I assume this indicates respecting robots.txt is out of scope for this exercise but is a definite requirement for web crawlers in general.


## Brain dump of considerations

- check accessability modifiers
- check logs levels
- nullability warnings
- benchmarking
## Tests

Run all unit and functional tests from the repository root:

```shell
dotnet test MonzoWebCrawler.slnx
```

Run only the functional tests:

```shell
dotnet test MonzoWebCrawler.FunctionalTests/MonzoWebCrawler.FunctionalTests.csproj
```

The functional tests launch the production console application with a local WireMock server
on a dynamically assigned port. They exercise startup, HTTP requests, HTML parsing, link
validation, batching, deduplication, unusable responses, redirects, and the final summary.
All HTTP destinations in the test pages are local; no public websites are required.
The child process has a 30-second timeout and is terminated if it does not finish.
