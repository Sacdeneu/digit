namespace Digit.Services.GitLab;

public class GitLabApiException : Exception
{
    public int StatusCode { get; }
    public string ResponseBody { get; }

    public GitLabApiException(int statusCode, string responseBody)
        : base($"GitLab API request failed with status {statusCode}: {Truncate(responseBody)}")
    {
        StatusCode = statusCode;
        ResponseBody = responseBody;
    }

    private static string Truncate(string body)
    {
        if (string.IsNullOrEmpty(body)) return string.Empty;
        return body.Length > 300 ? body.Substring(0, 300) + "..." : body;
    }
}
