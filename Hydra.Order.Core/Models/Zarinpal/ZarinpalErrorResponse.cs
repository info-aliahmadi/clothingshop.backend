using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hydra.Order.Core.Models.Zarinpal
{
    /// <summary>
    /// ZarinPal error payload: { "code": -9, "message": "...", "validations": [ { "field": "message" } ] }
    /// </summary>
    public class ZarinpalErrorResponse
    {
        public int code { get; set; }

        public string? message { get; set; }

        public JsonElement? validations { get; set; }

        public override string ToString()
        {
            var text = $"[{code}] {message}";
            if (validations is { ValueKind: JsonValueKind.Array or JsonValueKind.Object } v)
                text += " " + v.GetRawText();
            return text;
        }
    }

    /// <summary>
    /// ZarinPal returns an empty array ([]) instead of null/object for "data" on failure and for "errors" on success.
    /// This converter maps an array to null and deserializes objects normally.
    /// </summary>
    public class ZarinpalObjectOrEmptyArrayConverter<T> : JsonConverter<T?> where T : class
    {
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:
                    return null;
                case JsonTokenType.StartArray:
                    reader.Skip();
                    return null;
                default:
                    return JsonSerializer.Deserialize<T>(ref reader, options);
            }
        }

        public override void Write(Utf8JsonWriter writer, T? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }
            JsonSerializer.Serialize(writer, value, options);
        }
    }
}
