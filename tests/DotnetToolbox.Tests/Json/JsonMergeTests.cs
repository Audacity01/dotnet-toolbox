using System.Text.Json;
using System.Text.Json.Nodes;
using DotnetToolbox.Json;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace DotnetToolbox.Tests.Json;

public class JsonMergeTests
{
    [Fact]
    public void Nested_objects_are_merged_property_by_property()
    {
        const string Base = """{"Logging":{"Level":"Information","Console":true},"Name":"app"}""";
        const string Overlay = """{"Logging":{"Level":"Debug"},"Port":8080}""";

        // Regression: the old Merge was shallow, so "Console" was lost when "Logging" was overridden.
        JsonMerge.Merge(Base, Overlay)
            .ShouldBe("""{"Logging":{"Level":"Debug","Console":true},"Name":"app","Port":8080}""");
    }

    [Fact]
    public void Property_names_keep_their_casing()
    {
        // Names are compared ordinally and written back exactly as they appear in the input.
        var merged = JsonMerge.Merge("""{"ConnectionStrings":{"Db":"a"}}""", """{"ConnectionStrings":{"Cache":"b"}}""");

        merged.ShouldBe("""{"ConnectionStrings":{"Db":"a","Cache":"b"}}""");
    }

    [Fact]
    public void Names_are_compared_ordinally_even_for_case_insensitive_inputs()
    {
        var caseInsensitive = new JsonNodeOptions { PropertyNameCaseInsensitive = true };

        // Regression: a case-insensitive base made the overlay's "a" look like a duplicate of "A", so it was dropped.
        JsonMerge.Merge(JsonNode.Parse("""{"A":1}""", caseInsensitive), JsonNode.Parse("""{"a":2}"""))!
            .ToJsonString().ShouldBe("""{"A":1,"a":2}""");

        // A case-insensitive overlay must not merge "a" into "A" and then add "a" again.
        JsonMerge.Merge(JsonNode.Parse("""{"A":{"x":1}}"""), JsonNode.Parse("""{"a":{"y":2}}""", caseInsensitive))!
            .ToJsonString().ShouldBe("""{"A":{"x":1},"a":{"y":2}}""");

        // Exact matches still merge deeply.
        JsonMerge.Merge(JsonNode.Parse("""{"A":{"x":1}}""", caseInsensitive), JsonNode.Parse("""{"A":{"y":2}}""", caseInsensitive))!
            .ToJsonString().ShouldBe("""{"A":{"x":1,"y":2}}""");
    }

    [Theory]
    [InlineData(JsonArrayMergeMode.Replace, """{"tags":["c"]}""")]
    [InlineData(JsonArrayMergeMode.Concat, """{"tags":["a","b","c"]}""")]
    public void Array_mode_controls_how_arrays_combine(JsonArrayMergeMode mode, string expected) =>
        JsonMerge.Merge("""{"tags":["a","b"]}""", """{"tags":["c"]}""", mode).ShouldBe(expected);

    [Fact]
    public void Arrays_are_replaced_by_default() =>
        JsonMerge.Merge("""[1,2]""", """[3]""").ShouldBe("[3]");

    [Fact]
    public void Null_in_the_overlay_sets_the_value_to_null() =>
        JsonMerge.Merge("""{"a":1,"b":2}""", """{"a":null}""").ShouldBe("""{"a":null,"b":2}""");

    [Theory]
    [InlineData("""{"a":1}""", "42", "42")]
    [InlineData("42", """{"a":1}""", """{"a":1}""")]
    [InlineData("""{"a":{"b":1}}""", """{"a":"text"}""", """{"a":"text"}""")]
    [InlineData("""{"a":1}""", "null", "null")]
    [InlineData("null", """{"a":1}""", """{"a":1}""")]
    [InlineData("[1]", """{"a":1}""", """{"a":1}""")]
    public void Non_object_values_replace_the_base_value(string baseJson, string overlayJson, string expected) =>
        JsonMerge.Merge(baseJson, overlayJson, JsonArrayMergeMode.Concat).ShouldBe(expected);

    [Fact]
    public void Inputs_are_not_modified()
    {
        var baseNode = JsonNode.Parse("""{"a":{"b":1},"list":[1]}""")!;
        var overlay = JsonNode.Parse("""{"a":{"c":2},"list":[2]}""")!;

        var merged = JsonMerge.Merge(baseNode, overlay, JsonArrayMergeMode.Concat)!;
        merged["a"]!["b"] = 99;

        baseNode.ToJsonString().ShouldBe("""{"a":{"b":1},"list":[1]}""");
        overlay.ToJsonString().ShouldBe("""{"a":{"c":2},"list":[2]}""");
        merged.ToJsonString().ShouldBe("""{"a":{"b":99,"c":2},"list":[1,2]}""");
    }

    [Fact]
    public void Node_overload_defaults_to_replacing_arrays() =>
        JsonMerge.Merge(JsonNode.Parse("[1]"), JsonNode.Parse("[2]"))!.ToJsonString().ShouldBe("[2]");

    [Fact]
    public void Invalid_arguments_are_rejected()
    {
        Should.Throw<ArgumentNullException>(() => JsonMerge.Merge(null!, "{}"));
        Should.Throw<ArgumentNullException>(() => JsonMerge.Merge("{}", (string)null!));
        Should.Throw<JsonException>(() => JsonMerge.Merge("{", "{}"));
        Should.Throw<ArgumentOutOfRangeException>(() => JsonMerge.Merge("{}", "{}", (JsonArrayMergeMode)7));
    }

    [Property]
    public Property Merging_with_an_empty_object_round_trips_the_document() =>
        Prop.ForAll(JsonObjects().ToArbitrary(), json =>
        {
            var original = JsonNode.Parse(json);
            var merged = JsonNode.Parse(JsonMerge.Merge(json, "{}"));
            return JsonNode.DeepEquals(original, merged);
        });

    [Property]
    public Property Merging_a_document_into_itself_changes_nothing() =>
        Prop.ForAll(JsonObjects().ToArbitrary(), json =>
            JsonNode.DeepEquals(JsonNode.Parse(json), JsonNode.Parse(JsonMerge.Merge(json, json))));

    [Property]
    public Property Every_overlay_leaf_wins() =>
        Prop.ForAll(JsonObjects().ToArbitrary(), JsonObjects().ToArbitrary(), (baseJson, overlayJson) =>
        {
            var merged = JsonNode.Parse(JsonMerge.Merge(baseJson, overlayJson))!.AsObject();
            var overlay = JsonNode.Parse(overlayJson)!.AsObject();
            return overlay
                .Where(property => property.Value is not JsonObject)
                .All(property => JsonNode.DeepEquals(merged[property.Key], property.Value));
        });

    // Small random JSON objects: a few keys from a tiny alphabet so base and overlay often collide,
    // values are numbers, strings, booleans, null, arrays or one level of nested objects.
    private static Gen<string> JsonObjects()
    {
        var keys = Gen.Elements("a", "b", "c", "Name", "name");
        var scalars = Gen.OneOf(
            Gen.Choose(-1000, 1000).Select(i => (JsonNode?)i),
            Gen.Elements("x", "y", "Zürich").Select(s => (JsonNode?)s),
            Gen.Elements(true, false).Select(b => (JsonNode?)b),
            Gen.Constant<JsonNode?>(null));
        var arrays = scalars.ListOf().Select(items => (JsonNode?)new JsonArray([.. items.Select(item => item?.DeepClone())]));
        var leaves = Gen.OneOf(scalars, arrays);
        var nested = Gen.Zip(keys, leaves).ListOf().Select(ToObject);
        var values = Gen.OneOf(leaves, nested.Select(o => (JsonNode?)o));
        return Gen.Zip(keys, values).ListOf().Select(pairs => ToObject(pairs).ToJsonString());
    }

    private static JsonObject ToObject(IEnumerable<(string Key, JsonNode? Value)> pairs)
    {
        var result = new JsonObject();
        foreach (var (key, value) in pairs)
        {
            result[key] = value?.DeepClone();
        }

        return result;
    }
}
