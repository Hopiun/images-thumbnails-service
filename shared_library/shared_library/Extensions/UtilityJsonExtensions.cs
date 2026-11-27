namespace shared_library.Extensions;

using shared_library.RabbitMq.Core;
using System.Text;
using System.Text.Json;

public static class UtilityJsonExtensions
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static async Task PublishAsJsonAsync(this RabbitMqPublisher publisher, string exchange, string routingKey, object obj, bool mandatory = false)
    {
        string json = JsonSerializer.Serialize(obj, Options);

        byte[] body = Encoding.UTF8.GetBytes(json);

        await publisher.PublishAsync(exchange, routingKey, body, mandatory);
    }

    public static T? DeserializeJsonBody<T>(byte[] body)
    {
        string json = Encoding.UTF8.GetString(body);

        if (string.IsNullOrWhiteSpace(json))
            return default(T);

        return JsonSerializer.Deserialize<T>(json, Options)!;
    }
}
