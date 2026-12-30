using System.Text.Json;
using System.Text.Json.Serialization;

namespace Api.Features;

// The existing order form sends "" for an unlinked account or an unfinished date.
public sealed class OptionalValue<T> : JsonConverter<T?> where T : struct
{
    public override T? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String) throw new JsonException();
        var raw = reader.GetString();
        if (string.IsNullOrEmpty(raw)) return null;
        return JsonSerializer.Deserialize<T>(ref reader, options);
    }

    public override void Write(Utf8JsonWriter writer, T? value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, value.GetValueOrDefault(), options);
}
