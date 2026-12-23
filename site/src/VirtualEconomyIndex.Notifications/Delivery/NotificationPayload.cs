using System.Text.Json;

namespace VirtualEconomyIndex.Notifications.Delivery;

/// <summary>Reads the stored values of a notification; a missing required value throws <see cref="JsonException"/>.</summary>
public static class NotificationPayload
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { RespectRequiredConstructorParameters = true };

    public static TPayload Read<TPayload>(JsonElement payload)
        where TPayload : class =>
        payload.Deserialize<TPayload>(Options) ?? throw new JsonException("The payload is null.");
}
