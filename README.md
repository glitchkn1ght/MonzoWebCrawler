# MonzoWebCrawler

## Assumptions and Considerations

- I assumed we wouldn't want duplicate links displayed per page as i couldn't see any value in doing so. E.g. if /about appears in a pages links twice i only display it once. If this was a regular piece of work i would see clarification from product/other developers as appropriate.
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

The retry predicate explicitly permits only HTTP 408, 429, and 5xx responses,
network failures without an HTTP status, and attempt timeouts. Other HTTP errors,
such as 400, 401, 403, and 404, are returned without retrying. The same status
filter applies when an HttpRequestException contains an HTTP status code.

### File logging

Application and HTTP/Polly diagnostics are routed through Serilog to
`logs/crawler-YYYYMMDD.log`, relative to the process's working directory.
Explicit `Console.WriteLine` output remains in the console.

Configure logging using the `Serilog` section in appsettings. Development uses
Debug, Staging Warning, and Production Error as their default minimum levels;
shared settings use Information, with Microsoft categories at Warning.
HTTP and Polly messages are retained in the file when their log level is enabled.

Files roll daily and at 10 MB. The most recent 14 files are retained, and the
host disposes the logger and flushes pending events when it exits.
The `logs` directory is already ignored by Git. The sink path and retention
settings can be overridden in environment-specific settings files.
