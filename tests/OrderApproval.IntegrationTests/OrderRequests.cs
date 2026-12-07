using System.Net.Http.Json;
using System.Text.Json;

namespace OrderApproval.IntegrationTests;

internal static class OrderRequests
{
    public const int RegularCustomerId = 1;
    public const int PreferredCustomerId = 2;

    public static object[] SampleItems { get; } =
    [
        new { productName = "Industrial Sensor", quantity = 3, unitPrice = 100m },
        new { productName = "Cable Kit", quantity = 2, unitPrice = 50m }
    ];

    public static Task<HttpResponseMessage> PostOrderAsync(
        this HttpClient client, object body, CancellationToken cancellationToken) =>
        client.PostAsJsonAsync("/api/orders", body, cancellationToken);

    public static async Task<int> CreateOrderAsync(
        this HttpClient client, int customerId, CancellationToken cancellationToken)
    {
        var response = await client.PostOrderAsync(
            new { customerId, items = SampleItems }, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

        return body.GetProperty("id").GetInt32();
    }

    public static Task<HttpResponseMessage> ProcessOrderAsync(
        this HttpClient client, int orderId, CancellationToken cancellationToken) =>
        client.PostAsync($"/api/orders/{orderId}/process", content: null, cancellationToken);
}
