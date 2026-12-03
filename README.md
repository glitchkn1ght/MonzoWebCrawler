# MonzoWebCrawler

## Design Choices

- As i have not built anything similar i went with Anglesharp for html parsing as it's the most recommended library in .NET and i only needed quite basic functionality from it. 
- I'm using microsofts recommend approach for high performance [logging](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging) as it's best practice. However i know concurrency and Http requests are likely to be the actual bottlenecks here.
- In the case of receiving a redirect i am just returning the status code and not automatically following it. This at least prevents redirects 
out of the allowed subdomain which would skip the validation check. It is not ideal behaviour but a compromise given the limited time of the exercise.
 There is a lot more that could be done with concurrency in order increase performance. I did experiment with using .NET [Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) to achieve this but decided to abandon that approach for reasons of time and having limited experience with them.
- I did consider adding a front end to make the output a bit easier to read but decided against it for two reasons. First my front end knowledge is not extensive
and quite out of date, meaning i would lean entirely on AI in order to create it, which goes against the spirit of the exercise. Also the spec emphasizes structure
rather than UI so i thought it might be unneccessary. 

## Assumptions

- Given the spec is quite brief I have made a few assumptions about intended behaviour, however if this was a regular piece of work i would see clarification from product/other developers as appropriate.
- I thought we wouldn't want duplicate links displayed per page as i couldn't see any value in doing so. E.g. if '/about' appears in a pages links twice i only display it once. 
- I did check crawlme.monzo.com for a robots.txt but I think it doesn't have one. I assume this indicates respecting robots.txt is out of scope for this exercise but is a definite requirement for web crawlers in general.
## Crawl boundary

The starting URL is validated when the application host starts: it must be absolute,
have a host, and use a scheme permitted by `UriValidation:AllowedSchemes`.
The crawler derives its permitted host from `Crawler:StartingUrl`. Links on that exact
host are eligible across all paths; parent domains, sibling subdomains, child subdomains,
and unrelated hosts are excluded. `UriValidation:AllowedSchemes` still controls permitted
schemes (HTTP and HTTPS by default). There is no separate allowed-host setting.

For example, to crawl another host:

```shell
dotnet run --project MonzoWebCrawler -- --Crawler:StartingUrl=https://docs.example.com/guides/
```
