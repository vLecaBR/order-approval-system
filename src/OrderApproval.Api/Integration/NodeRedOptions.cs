namespace OrderApproval.Api.Integration;

public sealed class NodeRedOptions
{
    public const string SectionName = "NodeRed";

    public string BaseUrl { get; init; } = "http://localhost:1880";

    public string EvaluatePath { get; init; } = "/evaluate-order";

    public int TimeoutSeconds { get; init; } = 10;

    public bool HasValidBaseUrl =>
        Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    public bool HasValidEvaluatePath => !string.IsNullOrWhiteSpace(EvaluatePath);

    public bool HasValidTimeout => TimeoutSeconds > 0;
}
