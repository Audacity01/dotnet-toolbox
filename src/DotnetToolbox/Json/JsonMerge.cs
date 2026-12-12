using System.Text.Json;
using System.Text.Json.Nodes;

namespace DotnetToolbox.Json;

/// <summary>
/// Deep-merges JSON documents, for example a base settings file and an environment overlay.
/// </summary>
/// <remarks>
/// Objects are merged property by property, recursively. Any other overlay value (string, number, boolean,
/// <c>null</c> or, by default, an array) replaces the base value. Unlike RFC 7396 (JSON Merge Patch), a
/// <c>null</c> in the overlay sets the property to <c>null</c> instead of removing it. Property names are compared
/// ordinally and keep their original casing, even when an input was parsed with
/// <see cref="JsonNodeOptions.PropertyNameCaseInsensitive"/>. The inputs are never modified.
/// </remarks>
public static class JsonMerge
{
    /// <summary>Deep-merges <paramref name="overlay"/> into <paramref name="baseNode"/>; overlay arrays replace base arrays.</summary>
    /// <param name="baseNode">The base document; <see langword="null"/> means JSON <c>null</c>.</param>
    /// <param name="overlay">The document whose values win; <see langword="null"/> means JSON <c>null</c>.</param>
    /// <returns>A new node; neither input is modified.</returns>
    public static JsonNode? Merge(JsonNode? baseNode, JsonNode? overlay) =>
        Merge(baseNode, overlay, JsonArrayMergeMode.Replace);

    /// <summary>Deep-merges <paramref name="overlay"/> into <paramref name="baseNode"/>.</summary>
    /// <param name="baseNode">The base document; <see langword="null"/> means JSON <c>null</c>.</param>
    /// <param name="overlay">The document whose values win; <see langword="null"/> means JSON <c>null</c>.</param>
    /// <param name="arrayMode">Whether overlay arrays replace or extend base arrays.</param>
    /// <returns>A new node; neither input is modified.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayMode"/> is not a defined value.</exception>
    public static JsonNode? Merge(JsonNode? baseNode, JsonNode? overlay, JsonArrayMergeMode arrayMode)
    {
        if (arrayMode is not (JsonArrayMergeMode.Replace or JsonArrayMergeMode.Concat))
        {
            throw new ArgumentOutOfRangeException(nameof(arrayMode), arrayMode, "Unknown array merge mode.");
        }

        return MergeNodes(baseNode, overlay, arrayMode);
    }

    /// <summary>Deep-merges two JSON texts; overlay arrays replace base arrays.</summary>
    /// <param name="baseJson">The base document.</param>
    /// <param name="overlayJson">The document whose values win.</param>
    /// <returns>The merged document as compact JSON.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    /// <exception cref="JsonException">An argument is not valid JSON.</exception>
    public static string Merge(string baseJson, string overlayJson) =>
        Merge(baseJson, overlayJson, JsonArrayMergeMode.Replace);

    /// <summary>Deep-merges two JSON texts.</summary>
    /// <param name="baseJson">The base document.</param>
    /// <param name="overlayJson">The document whose values win.</param>
    /// <param name="arrayMode">Whether overlay arrays replace or extend base arrays.</param>
    /// <returns>The merged document as compact JSON.</returns>
    /// <exception cref="ArgumentNullException">A JSON argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="arrayMode"/> is not a defined value.</exception>
    /// <exception cref="JsonException">A JSON argument is not valid JSON.</exception>
    public static string Merge(string baseJson, string overlayJson, JsonArrayMergeMode arrayMode)
    {
        ArgumentNullException.ThrowIfNull(baseJson);
        ArgumentNullException.ThrowIfNull(overlayJson);

        var merged = Merge(JsonNode.Parse(baseJson), JsonNode.Parse(overlayJson), arrayMode);
        return merged?.ToJsonString() ?? "null";
    }

    private static JsonNode? MergeNodes(JsonNode? baseNode, JsonNode? overlay, JsonArrayMergeMode arrayMode)
    {
        if (baseNode is JsonObject baseObject && overlay is JsonObject overlayObject)
        {
            // An input parsed with PropertyNameCaseInsensitive looks names up case-insensitively, so all
            // lookups go through an ordinal dictionary and the case-sensitive result instead of the inputs.
            var overlayByName = new Dictionary<string, JsonNode?>(overlayObject.Count, StringComparer.Ordinal);
            foreach (var (name, overlayValue) in overlayObject)
            {
                overlayByName[name] = overlayValue;
            }

            var result = new JsonObject();
            foreach (var (name, baseValue) in baseObject)
            {
                result[name] = overlayByName.TryGetValue(name, out var overlayValue)
                    ? MergeNodes(baseValue, overlayValue, arrayMode)
                    : baseValue?.DeepClone();
            }

            foreach (var (name, overlayValue) in overlayObject)
            {
                if (!result.ContainsKey(name))
                {
                    result[name] = overlayValue?.DeepClone();
                }
            }

            return result;
        }

        if (arrayMode == JsonArrayMergeMode.Concat && baseNode is JsonArray baseArray && overlay is JsonArray overlayArray)
        {
            var result = new JsonArray();
            foreach (var item in baseArray)
            {
                result.Add(item?.DeepClone());
            }

            foreach (var item in overlayArray)
            {
                result.Add(item?.DeepClone());
            }

            return result;
        }

        return overlay?.DeepClone();
    }
}
