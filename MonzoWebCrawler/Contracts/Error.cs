namespace MonzoWebCrawler.Contracts;

public record Error
{
    public int Code { get; init; }

    public string Detail { get; init; } = string.Empty;
}

public static class Errors
{
    public static Error CouldNotParseHtml = new Error { Code = 201, Detail = "Could not parse html received from client." };

    public static Error NonSuccessCodeReceivedFromClient = new Error { Code = 101, Detail = "Non successful http status code received from client" };
}
