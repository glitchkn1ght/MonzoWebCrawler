# MonzoWebCrawler

## Brain dump of considerations

- concurrency
- consistent high perf logging (e.g. eventIds)
- what to do when cancellation requested. 
- appSettings driven config
- start adding tests
- naming
- robots.txt
- check accessability modifiers
- nullability warnings
### URI validation

`UriValidation:AllowedSchemes` contains the permitted URI schemes, and
`UriValidation:AllowedHost` is the exact allowed host (without a scheme or path).
Both comparisons are case-insensitive; child subdomains are not included automatically.
The defaults in `appsettings.json` allow HTTP/HTTPS and `crawlme.monzo.com`.
These settings can be overridden in any environment-specific appsettings file:

```json
{
  "UriValidation": {
    "AllowedSchemes": [ "https" ],
    "AllowedHost": "docs.example.com"
  }
}
```

.NET merges arrays by index across configuration providers. To override the shared
HTTP/HTTPS array with HTTPS only, use `[ "https", "https" ]` so both base entries
are replaced, or keep the full allowed list in just one configuration provider.
Changing the allowed host does not change the starting URL passed to `Crawl`.
