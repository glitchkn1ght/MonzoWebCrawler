# MonzoWebCrawler

## Design Choices

- I chose AngleSharp, a popular HTML parsing library for .NET, because it provides the functionality this crawler needs.
- I'm using Microsoft's recommended approach for high-performance [logging](https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging). However, HTTP requests and request scheduling are likely to have a greater impact on throughput.
- When receiving a redirect, I return the status code without following it automatically. This prevents requests from leaving the allowed subdomain without validation. It is a compromise given the time available for the exercise.
- I considered adding a front end to make the output easier to read but decided against it for two reasons. First, my front-end experience is limited and out of date, so I would rely heavily on AI to create it, which I felt would go against the spirit of the exercise. Second, the spec emphasises structure rather than UI, so a front end seemed unnecessary.
- The main opportunity to improve throughput is in request scheduling:
  - Requests run concurrently within each batch, but the crawler waits for the entire batch before parsing responses, processing links, and scheduling further requests.
  - Consequently, a single slow request delays the next batch, leaving some request capacity idle.
  - I experimented with .NET [Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) but chose batching to keep the implementation simple within the time available.

## Assumptions

- Given the brief spec, I have made a few assumptions about the intended behaviour. In a regular project, I would seek clarification from product colleagues and other developers as appropriate.
- Links are displayed once per page. For example, if `/about` appears twice in a page's links, it is displayed once.
- I did not find a `robots.txt` file when checking the target site so I treated robots.txt handling as outside this exercise's scope; it would be an important consideration for a production crawler.
- Empty 200 and 204 responses are recorded as successful pages with no links. Other empty successful responses are not currently handled explicitly.

## How to Run and Configure

Requires the .NET 10 SDK or a newer SDK that supports targeting .NET 10, plus the .NET 10 runtime. Run commands from the repository root.

- Settings come from `appsettings.json`, then `appsettings.{Environment}.json`. `DOTNET_ENVIRONMENT` selects the environment and defaults to `Development` when unset.
- Environment variables and command-line arguments can override application settings.

```shell
dotnet run --project MonzoWebCrawler
```

The default starting URL is `https://crawlme.monzo.com/`. Override the URL, maximum concurrent requests per batch, and request timeout:

```shell
dotnet run --project MonzoWebCrawler -- --Crawler:StartingUrl=https://crawlme.monzo.com/ --Crawler:BatchSize=4 --Crawler:HttpTimeout=00:00:05
```

## Tests

Run all unit and functional tests from the repository root:

```shell
dotnet test MonzoWebCrawler.slnx
```
