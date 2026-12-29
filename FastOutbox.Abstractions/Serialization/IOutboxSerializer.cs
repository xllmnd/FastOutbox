namespace FastOutbox.Abstractions.Serialization;

public interface IOutboxSerializer {
    string Serialize<T>(T value);
    object? Deserialize(string payload, Type targetType);
}
