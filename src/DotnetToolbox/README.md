# Audacity01.DotnetToolbox

A small, tested set of .NET 10 helpers that the base class library does not already provide.
Every member has XML docs, the public API is tracked, and the assembly is trimming- and AOT-compatible.

```csharp
using DotnetToolbox.Formatting;
using DotnetToolbox.Json;
using DotnetToolbox.Numerics;
using DotnetToolbox.Results;
using DotnetToolbox.Text;
using DotnetToolbox.Time;
using DotnetToolbox.Validation;

"Crème Brûlée: 10 tips!".ToSlug();                       // "creme-brulee-10-tips"
DateTimeOffset.UtcNow.AddMinutes(-5).ToRelativeTime();   // "5 minutes ago"
BusinessDays.Between(new(2026, 12, 11), new(2026, 12, 14)); // 1 (Friday to Monday)
21.ToOrdinal();                                          // "21st"
FileSize.Format(1_572_864);                              // "1.5 MiB" (en-US)
Luhn.IsValid("4111 1111 1111 1111");                     // true
JsonMerge.Merge("""{"a":{"x":1}}""", """{"a":{"y":2}}"""); // {"a":{"x":1,"y":2}}
IntegerMath.Lcm(50_000, 50_000);                         // 50000, no intermediate overflow
Result.Try(() => int.Parse("42")).Map(n => n * 2);       // Ok(84)
```

`DotnetToolbox.Resilience.Retry.ExecuteAsync` retries an async operation with exponential backoff,
full jitter, an exception filter, cancellation and an injectable `TimeProvider`.

Source, design notes and the list of helpers that were removed in favour of the BCL:
https://github.com/Audacity01/dotnet-toolbox
