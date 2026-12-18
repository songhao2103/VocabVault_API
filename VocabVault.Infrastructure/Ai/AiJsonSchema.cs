using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization.Metadata;

namespace VocabVault.Infrastructure.Ai;

/// <summary>
/// Sinh JSON Schema từ kiểu .NET để yêu cầu AI trả về đúng cấu trúc (structured output),
/// và deserialize kết quả bằng cùng một cấu hình JSON. Dùng chung cho mọi nhà cung cấp AI.
/// </summary>
internal static class AiJsonSchema
{
    public static readonly JsonSerializerOptions SerializerOptions = CreateOptions();

    private static readonly ConcurrentDictionary<Type, JsonNode> Cache = new();

    private static readonly JsonSchemaExporterOptions ExporterOptions = new()
    {
        TreatNullObliviousAsNonNullable = true
    };

    public static JsonNode For<T>() =>
        Cache.GetOrAdd(typeof(T), type => SerializerOptions.GetJsonSchemaAsNode(type, ExporterOptions));

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            // Field non-nullable được đánh dấu bắt buộc trong schema; thiếu field thì deserialize thất bại.
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true
        };
        options.MakeReadOnly();
        return options;
    }
}
