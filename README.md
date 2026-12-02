# MonzoWebCrawler

## Assumptions and Considerations

- I assumed we wouldn't want duplicate links displayed per page as i couldn't see any value in doing so. E.g. if /about appears in a pages links twice i only display it once. If this was a regular piece of work i would see clarification from product/other developers as appropriate.
- There is a lot more that could be done with concurrency in order increase performance. I did experiment with using .NET [Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) to achieve this but decided to abandon that approach for reasons of time and having limited experience with them.
- I'm using microsofts recommend approach for high performance [logging](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging) as it's best practice. However i know concurrency and Http requests are likely to be the actual bottlenecks here.
- I'm not handling redirects for time.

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