using System.Globalization;
using DotnetToolbox.Formatting;
using DotnetToolbox.Json;
using DotnetToolbox.Numerics;
using DotnetToolbox.Results;
using DotnetToolbox.Text;
using DotnetToolbox.Time;
using DotnetToolbox.Validation;

namespace DotnetToolbox.Tests;

/// <summary>Keeps the examples in src/DotnetToolbox/README.md (the NuGet readme) honest.</summary>
public class ReadmeExamplesTests
{
    [Fact]
    public void Package_readme_examples_produce_the_documented_output()
    {
        "Crème Brûlée: 10 tips!".ToSlug().ShouldBe("creme-brulee-10-tips");
        DateTimeOffset.UtcNow.AddMinutes(-5).ToRelativeTime().ShouldBe("5 minutes ago");
        BusinessDays.Between(new(2026, 12, 11), new(2026, 12, 14)).ShouldBe(1);
        21.ToOrdinal().ShouldBe("21st");
        FileSize.Format(1_572_864, FileSizeUnits.Iec, CultureInfo.GetCultureInfo("en-US")).ShouldBe("1.5 MiB");
        Luhn.IsValid("4111 1111 1111 1111").ShouldBeTrue();
        JsonMerge.Merge("""{"a":{"x":1}}""", """{"a":{"y":2}}""").ShouldBe("""{"a":{"x":1,"y":2}}""");
        IntegerMath.Lcm(50_000, 50_000).ShouldBe(50_000);
        Result.Try(() => int.Parse("42", CultureInfo.InvariantCulture)).Map(n => n * 2).ToString().ShouldBe("Ok(84)");
    }
}
