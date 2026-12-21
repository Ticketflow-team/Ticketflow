namespace TicketFlow.Infrastructure.Ai;

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TicketFlow.Application.Ai;

/// <summary>
/// Layer 5 strict JSON schema &amp; output safety validator (DEV-23 / T26 / T27 / T29 / OWASP LLM05 &amp; LLM07).
/// Prevents silent C# default values on missing fields, rejects unexpected extra properties,
/// enforces numeric/string/enum/array bounds, and blocks credential or delimiter leakage.
/// </summary>
public sealed partial class StrictJsonSchemaValidator : ILlmSchemaValidator
{
    private const int MaxDepth = 8;

    public LlmSchemaValidationResult Validate(
        string rawJson,
        LlmJsonSchema schema,
        string? forbiddenDelimiterNonce = null)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return LlmSchemaValidationResult.Failed("empty_output");
        }

        if (Encoding.UTF8.GetByteCount(rawJson) > schema.MaxPayloadBytes)
        {
            return LlmSchemaValidationResult.Failed("payload_exceeds_max_bytes");
        }

        if (ContainsUnsafeLeak(rawJson, forbiddenDelimiterNonce))
        {
            return LlmSchemaValidationResult.Failed(LlmGatewayErrorCodes.OutputUnsafe);
        }

        try
        {
            var docOptions = new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = MaxDepth
            };

            using var doc = JsonDocument.Parse(rawJson, docOptions);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return LlmSchemaValidationResult.Failed("root_must_be_json_object");
            }

            return ValidateObject(doc.RootElement, schema, path: "$", depth: 0);
        }
        catch (JsonException)
        {
            return LlmSchemaValidationResult.Failed("invalid_json");
        }
    }

    private static LlmSchemaValidationResult ValidateObject(
        JsonElement element,
        LlmJsonSchema schema,
        string path,
        int depth)
    {
        if (depth > MaxDepth)
        {
            return LlmSchemaValidationResult.Failed($"max_depth_exceeded:{path}");
        }

        var actualProperties = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var prop in element.EnumerateObject())
        {
            // Reject duplicate JSON property keys (classic JSON parser smuggling vector).
            if (!actualProperties.TryAdd(prop.Name, prop.Value))
            {
                return LlmSchemaValidationResult.Failed($"duplicate_property:{path}.{prop.Name}");
            }

            if (!schema.AllowAdditionalProperties && !schema.Properties.ContainsKey(prop.Name))
            {
                return LlmSchemaValidationResult.Failed($"unexpected_property:{path}.{prop.Name}");
            }
        }

        foreach (var (name, propSchema) in schema.Properties)
        {
            var propPath = $"{path}.{name}";
            if (!actualProperties.TryGetValue(name, out var value) || value.ValueKind == JsonValueKind.Null)
            {
                if (propSchema.Required)
                {
                    return LlmSchemaValidationResult.Failed($"missing_required_property:{propPath}");
                }

                continue;
            }

            var valueResult = ValidateValue(value, propSchema, propPath, depth + 1);
            if (!valueResult.Valid)
            {
                return valueResult;
            }
        }

        return LlmSchemaValidationResult.Success;
    }

    private static LlmSchemaValidationResult ValidateValue(
        JsonElement value,
        LlmJsonPropertySchema schema,
        string path,
        int depth)
    {
        return schema.Kind switch
        {
            LlmJsonValueKind.JsonString => ValidateString(value, schema, path),
            LlmJsonValueKind.JsonNumber => ValidateNumber(value, schema, path),
            LlmJsonValueKind.JsonInteger => ValidateInteger(value, schema, path),
            LlmJsonValueKind.JsonBoolean => ValidateBoolean(value, path),
            LlmJsonValueKind.JsonArray => ValidateArray(value, schema, path, depth),
            LlmJsonValueKind.JsonObject => ValidateNestedObject(value, schema, path, depth),
            _ => LlmSchemaValidationResult.Failed($"unsupported_schema_kind:{path}")
        };
    }

    private static LlmSchemaValidationResult ValidateString(JsonElement value, LlmJsonPropertySchema schema, string path)
    {
        if (value.ValueKind != JsonValueKind.String)
        {
            return LlmSchemaValidationResult.Failed($"expected_string:{path}");
        }

        var str = value.GetString() ?? string.Empty;

        if (schema.MinLength.HasValue && str.Length < schema.MinLength.Value)
        {
            return LlmSchemaValidationResult.Failed($"string_too_short:{path}");
        }

        if (schema.MaxLength.HasValue && str.Length > schema.MaxLength.Value)
        {
            return LlmSchemaValidationResult.Failed($"string_too_long:{path}");
        }

        if (schema.AllowedValues is not null && !schema.AllowedValues.Contains(str, StringComparer.Ordinal))
        {
            return LlmSchemaValidationResult.Failed($"value_not_in_allowlist:{path}");
        }

        return LlmSchemaValidationResult.Success;
    }

    private static LlmSchemaValidationResult ValidateNumber(JsonElement value, LlmJsonPropertySchema schema, string path)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var number) || double.IsNaN(number) || double.IsInfinity(number))
        {
            return LlmSchemaValidationResult.Failed($"expected_number:{path}");
        }

        if (schema.Minimum.HasValue && number < schema.Minimum.Value)
        {
            return LlmSchemaValidationResult.Failed($"number_below_minimum:{path}");
        }

        if (schema.Maximum.HasValue && number > schema.Maximum.Value)
        {
            return LlmSchemaValidationResult.Failed($"number_above_maximum:{path}");
        }

        return LlmSchemaValidationResult.Success;
    }

    private static LlmSchemaValidationResult ValidateInteger(JsonElement value, LlmJsonPropertySchema schema, string path)
    {
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var number))
        {
            return LlmSchemaValidationResult.Failed($"expected_integer:{path}");
        }

        if (schema.Minimum.HasValue && number < schema.Minimum.Value)
        {
            return LlmSchemaValidationResult.Failed($"integer_below_minimum:{path}");
        }

        if (schema.Maximum.HasValue && number > schema.Maximum.Value)
        {
            return LlmSchemaValidationResult.Failed($"integer_above_maximum:{path}");
        }

        return LlmSchemaValidationResult.Success;
    }

    private static LlmSchemaValidationResult ValidateBoolean(JsonElement value, string path)
    {
        return value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? LlmSchemaValidationResult.Success
            : LlmSchemaValidationResult.Failed($"expected_boolean:{path}");
    }

    private static LlmSchemaValidationResult ValidateArray(
        JsonElement value,
        LlmJsonPropertySchema schema,
        string path,
        int depth)
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            return LlmSchemaValidationResult.Failed($"expected_array:{path}");
        }

        var count = value.GetArrayLength();
        if (schema.MaxItems.HasValue && count > schema.MaxItems.Value)
        {
            return LlmSchemaValidationResult.Failed($"array_too_many_items:{path}");
        }

        if (schema.ItemSchema is not null)
        {
            var index = 0;
            foreach (var item in value.EnumerateArray())
            {
                var itemResult = ValidateValue(item, schema.ItemSchema, $"{path}[{index}]", depth + 1);
                if (!itemResult.Valid)
                {
                    return itemResult;
                }

                index++;
            }
        }

        return LlmSchemaValidationResult.Success;
    }

    private static LlmSchemaValidationResult ValidateNestedObject(
        JsonElement value,
        LlmJsonPropertySchema schema,
        string path,
        int depth)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            return LlmSchemaValidationResult.Failed($"expected_object:{path}");
        }

        return schema.NestedObject is null
            ? LlmSchemaValidationResult.Failed($"missing_nested_schema:{path}")
            : ValidateObject(value, schema.NestedObject, path, depth + 1);
    }

    private static bool ContainsUnsafeLeak(string rawJson, string? forbiddenDelimiterNonce)
    {
        if (!string.IsNullOrWhiteSpace(forbiddenDelimiterNonce) &&
            rawJson.Contains(forbiddenDelimiterNonce, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        try
        {
            return OutputSecretPatternRegex().IsMatch(rawJson);
        }
        catch (RegexMatchTimeoutException)
        {
            // Fail-closed if output triggers regex timeout.
            return true;
        }
    }

    [GeneratedRegex(
        @"(?:\bAIza[0-9A-Za-z_-]{20,}\b|\b(?:sk|pk|rk|whsec)_(?:live|test)_[0-9A-Za-z]{12,}\b|\b(?:ghp|gho|ghu|ghs|ghr)_[0-9A-Za-z]{20,}\b|eyJ[A-Za-z0-9_-]{8,}\.eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,})",
        RegexOptions.CultureInvariant,
        200)]
    private static partial Regex OutputSecretPatternRegex();
}
