# MonzoWebCrawler

## Assumptions and Considerations

- I assumed we wouldn't want duplicate links displayed per page as i couldn't see any value in doing so. E.g. if /about appears in a pages links twice i only display it once.
- There is a lot more that could be done with concurrency in order increase performance. I did experiment with using .NET [Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) to achieve this but decided to abandon that approach for reasons of time and having limited experience with them.
- I'm using microsofts recommend approach for high performance [logging](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging) as it's best practice. However i know concurrency and Http requests are likely to be the actual bottlenecks here.
- 

## Brain dump of considerations

- concurrency - somewhat done, mention the idea of channels in the considerations section here.
- consistent high perf logging (e.g. eventIds)
- what to do when cancellation requested. 
- appSettings driven config - done.
- start adding tests - done. 
- naming
- robots.txt
- check accessability modifiers
- nullability warnings
- in assumptions talk about not wanting to display duplicate links in a page
- benchmarking
### HTTP resilience

The page client uses Microsoft's standard HTTP resilience handler: retries with
exponential backoff and jitter, circuit breaking, concurrency limiting, and
pipeline timeouts. GET requests can be retried up to three times for transient
HTTP failures (408, 429, and 5xx), transport failures, and attempt timeouts.
Retries are disabled for unsafe methods. Ordinary 404 responses are not retried.

`Crawler:HttpTimeout` still caps the complete HttpClient operation, including
retries and response buffering. The standard pipeline also has a 30-second total
limit and a 10-second per-attempt limit. The earliest deadline wins, so the
configured default of 10 seconds can stop the operation before all retries run.
Caller cancellation is propagated. The existing page client returns an empty
string after a non-success response or an exhausted non-cancellation failure.
