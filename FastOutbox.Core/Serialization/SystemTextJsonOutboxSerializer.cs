using System.Text.Json;
using FastOutbox.Abstractions.Serialization;

namespace FastOutbox.Core.Serialization;

public sealed class SystemTextJsonOutboxSerializer : IOutboxSerializer {
    private static readonly JsonSerializerOptions DefaultOptions = new(JsonSerializerDefaults.Web);

    //public string Serialize<T>(T value)
    //    => JsonSerializer.Serialize(value, DefaultOptions);

    public string Serialize<T>(T value) {
        if (value is null)
            return string.Empty;

        // Serialize using value.GetType() so derived event properties are preserved
        return JsonSerializer.Serialize(value, value.GetType(), DefaultOptions);
    }


    public object? Deserialize(string payload, Type targetType)
        => JsonSerializer.Deserialize(payload, targetType, DefaultOptions);
}
