using System;
using System.Text.Json;

namespace DotnetToolbox.Helpers
{
    public static class JsonHelper
    {
        private static readonly JsonSerializerOptions PrettyOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public static string Merge(string json1, string json2)
        {
            using var doc1 = JsonDocument.Parse(json1);
            using var doc2 = JsonDocument.Parse(json2);

            var merged = new System.Collections.Generic.Dictionary<string, JsonElement>();

            foreach (var prop in doc1.RootElement.EnumerateObject())
                merged[prop.Name] = prop.Value.Clone();

            foreach (var prop in doc2.RootElement.EnumerateObject())
                merged[prop.Name] = prop.Value.Clone();

            return JsonSerializer.Serialize(merged, PrettyOptions);
        }
    }
}
