# DotnetToolbox

[![CI](https://github.com/Audacity01/dotnet-toolbox/actions/workflows/ci.yml/badge.svg)](https://github.com/Audacity01/dotnet-toolbox/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](global.json)

A small, tested .NET 10 library of helpers that the base class library does not already provide:
Unicode-aware slugs, relative time and business days, ordinals and file sizes, a Luhn check,
JSON deep merge, `Result<T>`, overflow-safe integer math and a retry loop with backoff.

> **Status:** 1.0.0 is ready to publish as `Audacity01.DotnetToolbox` but is **not on NuGet yet**.
>
> **Provenance:** written in March and April 2026 as a personal grab bag of about 100 helper methods. In
> December 2026 it was cut down to the helpers that fill a real gap, and each one was rewritten with tests for
> the bugs the old versions had. The [removed list](#what-was-removed-and-why) explains every cut.

## What it does

| Area | Namespace | Members |
|---|---|---|
| Text | `DotnetToolbox.Text` | `ToSlug()`, `ToSlug(maxLength)` |
| Time | `DotnetToolbox.Time` | `ToRelativeTime()` for `DateTime` and `DateTimeOffset`, `BusinessDays.Between()` |
| Formatting | `DotnetToolbox.Formatting` | `ToOrdinal()`, `FileSize.Format()` |
| Validation | `DotnetToolbox.Validation` | `Luhn.IsValid()`, `Luhn.ComputeCheckDigit()` |
| JSON | `DotnetToolbox.Json` | `JsonMerge.Merge()` (deep, non-mutating) |
| Results | `DotnetToolbox.Results` | `Result<T>`, `Result.Ok/Fail/Try`, `Map`, `Bind`, `Match` |
| Numerics | `DotnetToolbox.Numerics` | `IntegerMath.Factorial/Gcd/Lcm/IsPrime` for any `IBinaryInteger<T>` |
| Resilience | `DotnetToolbox.Resilience` | `Retry.ExecuteAsync()` with `RetryOptions` |

No dependencies, XML docs on every public member, the public API tracked in
[`PublicAPI.Unshipped.txt`](src/DotnetToolbox/PublicAPI.Unshipped.txt), and the assembly is marked
`IsAotCompatible`, so the trimming and AOT analyzers run on every build.

## Quick start

Requires the .NET 10 SDK or later. These are the commands CI runs:

```bash
git clone https://github.com/Audacity01/dotnet-toolbox.git && cd dotnet-toolbox
dotnet build --configuration Release
dotnet test --configuration Release
```

To use the library before it is on NuGet, reference `src/DotnetToolbox/DotnetToolbox.csproj`, or download the
`nupkg` artifact from a CI run. After the first release it will be `dotnet add package Audacity01.DotnetToolbox`.

## Usage

Every output below is asserted in [`ReadmeExamplesTests`](tests/DotnetToolbox.Tests/ReadmeExamplesTests.cs).

### Text

```csharp
using DotnetToolbox.Text;

"Crème Brûlée: 10 tips!".ToSlug();         // "creme-brulee-10-tips"
"Ærøskøbing Straße".ToSlug();             // "aeroskobing-strasse"
"The quick brown fox".ToSlug(maxLength: 12); // "the-quick" (cuts at a word boundary)
```

### Time

```csharp
using DotnetToolbox.Time;
using Microsoft.Extensions.Time.Testing; // FakeTimeProvider, from the Microsoft.Extensions.TimeProvider.Testing package

// Any TimeProvider works; without one, the overloads use TimeProvider.System.
var now = new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
var clock = new FakeTimeProvider(now);

now.AddMinutes(-5).ToRelativeTime(clock);          // "5 minutes ago"
now.AddDays(3).ToRelativeTime(clock);              // "in 3 days"
now.UtcDateTime.AddHours(-2).ToRelativeTime(clock); // "2 hours ago" (DateTimeKind.Utc is honoured)

BusinessDays.Between(new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 14)); // 1 (Friday to Monday)
BusinessDays.Between(new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 28),
    holidays: [new DateOnly(2026, 12, 25)]);                                // 4
```

### Formatting

```csharp
using System.Globalization;
using DotnetToolbox.Formatting;

1.ToOrdinal();   // "1st"
112.ToOrdinal(); // "112th"
FileSize.Format(1_572_864, FileSizeUnits.Iec, CultureInfo.InvariantCulture); // "1.5 MiB"
FileSize.Format(1_500_000, FileSizeUnits.Si, CultureInfo.InvariantCulture);  // "1.5 MB"
FileSize.Format(1_048_575, FileSizeUnits.Iec, CultureInfo.InvariantCulture); // "1 MiB" (rounding carries over)
```

### Validation

```csharp
using DotnetToolbox.Validation;

Luhn.IsValid("4111 1111 1111 1111"); // true
Luhn.IsValid("4111 1111 1111 1112"); // false
Luhn.ComputeCheckDigit("7992739871"); // 3
```

### JSON

```csharp
using DotnetToolbox.Json;

JsonMerge.Merge(
    """{"Logging":{"Level":"Information","Console":true},"Hosts":["a"]}""",
    """{"Logging":{"Level":"Debug"},"Hosts":["b"]}""");
// {"Logging":{"Level":"Debug","Console":true},"Hosts":["b"]}

JsonMerge.Merge("""{"Hosts":["a"]}""", """{"Hosts":["b"]}""", JsonArrayMergeMode.Concat);
// {"Hosts":["a","b"]}
```

### Results

```csharp
using System.Globalization;
using DotnetToolbox.Results;

static Result<int> ParsePort(string text) =>
    int.TryParse(text, CultureInfo.InvariantCulture, out var port) && port is > 0 and < 65536
        ? Result.Ok(port)
        : Result.Fail<int>($"'{text}' is not a valid port");

ParsePort("8080").Map(port => $"http://localhost:{port}"); // Ok(http://localhost:8080)
ParsePort("99999").Match(port => "ok", error => error);    // "'99999' is not a valid port"
```

### Numerics

```csharp
using System.Numerics;
using DotnetToolbox.Numerics;

IntegerMath.Gcd(-12, 18);              // 6
IntegerMath.Lcm(50_000, 50_000);       // 50000 (the old helper returned 35899)
IntegerMath.Factorial<long>(20);       // 2432902008176640000
IntegerMath.Factorial<BigInteger>(25); // 15511210043330985984000000
IntegerMath.Factorial<long>(21);       // throws OverflowException instead of wrapping around
IntegerMath.IsPrime(int.MaxValue);     // true
IntegerMath.IsPrime(18_446_744_073_709_551_557UL); // true in microseconds (deterministic Miller-Rabin)
```

### Resilience

```csharp
using DotnetToolbox.Resilience;

var options = new RetryOptions
{
    MaxRetries = 4,
    BaseDelay = TimeSpan.FromMilliseconds(250), // waits up to 250 ms, 500 ms, 1 s, 2 s (full jitter)
    ShouldRetry = ex => ex is HttpRequestException or TimeoutException,
    OnRetry = attempt => Console.WriteLine($"retry {attempt.RetryNumber} in {attempt.Delay}: {attempt.Exception.Message}"),
};

// http is an HttpClient; url and cancellationToken come from the caller.
var body = await Retry.ExecuteAsync(ct => http.GetStringAsync(url, ct), options, cancellationToken);
```

## Why this exists next to the BCL

- Each helper fills a gap: .NET has no slug, relative-time, business-day, ordinal, file-size, Luhn or
  JSON-merge API, and its only GCD is `BigInteger.GreatestCommonDivisor`.
- It stays small on purpose. Anything the BCL now covers was deleted rather than wrapped, so there is
  nothing here that collides with `System.Linq` or `System.Math`.
- It is a lightweight choice, not a replacement for the big libraries. For localized text use
  [Humanizer](https://github.com/Humanizr/Humanizer); for retries in services use
  [Microsoft.Extensions.Resilience](https://learn.microsoft.com/dotnet/core/resilience/); for richer
  result types use [FluentResults](https://github.com/altmann/FluentResults) or
  [ErrorOr](https://github.com/amantinband/error-or).

## What was removed and why

The pre-1.0 code had about 100 public methods and constructors: 78 on `main` and the rest on the
`add-config-stopwatch-result` branch, which was still an open pull request. About 80 were removed:

| Removed | Use instead | Why |
|---|---|---|
| `Chunk`, `Shuffle`, `RandomElement` | `Enumerable.Chunk`, `Enumerable.Shuffle` / `Random.Shared.Shuffle`, `Random.Shared.GetItems` | BCL duplicates. `Chunk` had the same signature as `Enumerable.Chunk`, so importing both namespaces caused CS0121 ambiguous-call errors. |
| `Clamp`, `IsBetween`, `IsEven`, `IsOdd`, `ToPercentage` | `Math.Clamp`, plain comparisons | One-liners; `ToPercentage` depended on the current culture. |
| `Guard` | `ArgumentNullException.ThrowIfNull`, `ArgumentOutOfRangeException.ThrowIfNegative` and friends | BCL duplicates. |
| `IsValidIpAddress` | `IPAddress.TryParse` | BCL duplicate, and it accepted `1.2.3.+4` because `int.TryParse` allows a sign. |
| `ToBase64`, `FromBase64`, `HashSha256`, `HashMd5`, `GenerateToken`, `GenerateApiKey` | `Convert.ToBase64String`, `Base64Url`, `SHA256.HashData` + `Convert.ToHexStringLower`, `RandomNumberGenerator.GetString` | BCL duplicates; MD5 should not be offered; `GenerateApiKey` produced keys of varying length. |
| `HttpHelper` | `HttpClient.GetFromJsonAsync` / `PostAsJsonAsync` with `IHttpClientFactory` | BCL duplicates; `IsReachableAsync` created and leaked an `HttpClient` on every call. |
| `EnumHelper` | `Enum.Parse<T>`, `Enum.GetValues<T>`, `Enum.TryParse<T>` | BCL duplicates; `GetDescription` relied on reflection that is not trim-safe. |
| `JsonHelper.Serialize/Deserialize/IsValid/GetValue` | `JsonSerializer` with `JsonSerializerOptions.Web` | Serialize wrote camelCase but Deserialize read with case-sensitive defaults, so a round-trip silently lost every property. |
| `Truncate`, `IsValidEmail`, `RemoveWhitespace`, `Capitalize` | `MailAddress.TryCreate`, string APIs | One-liners; `Truncate` returned `maxLength + 3` characters. |
| `DateTimeExtensions`, `IsWeekend`, `StartOfWeek` | `DayOfWeek` checks, `DateOnly` | One-liners tied to the local clock (`DateTime.Today`), so callers could not test them. |
| `DictionaryExtensions`, `IsNullOrEmpty`, `ToDictionarySafe` | `GetValueOrDefault`, `CollectionsMarshal`, `DistinctBy(...).ToDictionary(...)` | Covered by the BCL. |
| `ReadFileSafe`, `WriteFileSafe`, `GetTempFilePath` | `File` APIs with real error handling | They swallowed every exception and returned `null`/`false`. |
| `Average`, `Median`, `StandardDeviation`, `Map` | LINQ, a statistics library | Out of scope; `Map` produced NaN or infinity for an empty source range. |
| `IsValidUrl`, `IsValidPhoneNumber`, `IsStrongPassword` | `Uri.TryCreate`, your own policy | The last two encoded one product's rules. |
| `SimpleConfig`, `StopwatchHelper` | `Microsoft.Extensions.Configuration`, `Stopwatch.GetTimestamp` / `GetElapsedTime` | Re-implementations with fewer features; `Save()` dropped comments from the file. |
| `Retry.Execute` (sync) | `Retry.ExecuteAsync` | Blocked a thread with `Thread.Sleep`. |

What stayed was fixed: `ToSlug` deleted accented letters ("Crème" became "crme"), `ToRelativeTime` compared UTC
values with `DateTime.Now` and returned "just now" for every future date, `FormatFileSize` printed 1,048,575 bytes
as "1024 KB", `IsValidCreditCard` accepted Arabic-Indic digits, `LCM(50000, 50000)` overflowed to 35899,
`Factorial(21)` returned a negative number, `IsPrime(int.MaxValue)` returned false, and `Retry` waited a linear delay
and rethrew with `throw lastException`, which reset the stack trace. Each bug has a regression test.

## Design decisions

- **Narrow beats broad.** A helper library is only worth a dependency if every member is something the BCL
  does not do. I deleted about 80 methods instead of polishing them.
- **Generic math for the integer helpers.** One `Gcd<T>` covers `int`, `long`, `Int128` and `BigInteger`,
  and `checked` arithmetic turns silent wrap-around into an `OverflowException`.
- **Time comes in through `TimeProvider`.** Anything that reads the clock takes a `TimeProvider`, so tests
  use `FakeTimeProvider` instead of sleeping or depending on the machine's time zone.
- **Retry decides in an exception filter.** `catch (Exception) when (...)` means the final exception is never
  caught, so it propagates with its original stack trace and no `ExceptionDispatchInfo` is needed.
- **The public API is a reviewed artifact.** PublicApiAnalyzers fail the build when a public member changes
  without an update to `PublicAPI.*.txt`, so API changes show up in pull requests.

## Testing and quality

```bash
dotnet test --configuration Release   # unit tests + FsCheck property tests, fails below 90% coverage
dotnet format --verify-no-changes     # formatting and code style
```

- 267 tests, including FsCheck property tests (for example `Gcd` against `BigInteger`, `IsPrime` against trial
  division, slug shape and idempotence, Luhn check digits, JSON merge round-trips). Coverage in December 2026:
  99.6% of lines and 97% of branches. The one uncovered line is the trial-division answer for a prime above
  `ulong.MaxValue`, which takes over a billion trial divisions to reach.
- `dotnet test` fails when line or branch coverage drops below 90%. CI writes the coverage table to the job summary.
- The build treats warnings as errors with `AnalysisLevel` `latest-recommended`, nullable reference types,
  enforced code style, required XML docs, the public API analyzers and the trimming/AOT analyzers.
- [CI](.github/workflows/ci.yml) runs on Ubuntu and Windows for every push to `main` and every pull request.
  It also fails on tracked build output and on packages with known vulnerabilities
  (`dotnet list package --vulnerable --include-transitive`), and it packs the `.nupkg` and `.snupkg`.
- Releases come from `vX.Y.Z` tags via [release.yml](.github/workflows/release.yml), which publishes to
  NuGet only when a `NUGET_API_KEY` secret is configured. Versions come from tags through MinVer, and SourceLink
  maps the symbols to this repository.

## Configuration

None. The library reads no environment variables or files; behaviour is set in code through method
arguments, `RetryOptions` and `TimeProvider`.

## Limitations and roadmap

- Not on NuGet yet. Next step: publish 1.0.0 from a tag, then move the release from an API key to NuGet
  trusted publishing (OIDC).
- `ToRelativeTime` and `ToOrdinal` are English only. Months count as 30 days and years as 365.
- `ToSlug` keeps Latin letters only; other scripts are dropped rather than transliterated.
- `IsPrime` is a deterministic Miller-Rabin test up to `ulong.MaxValue`. Larger `Int128`, `UInt128` and
  `BigInteger` values fall back to trial division, which is only practical when they have a small factor.
- `JsonMerge` sets `null` where the overlay has `null`; it does not implement RFC 7396 removal.

## License and credits

[MIT](LICENSE), Copyright (c) 2026 Vaibhav Joshi.

The jitter strategy follows "Exponential Backoff And Jitter" from the AWS Architecture Blog. The card numbers in
the tests are the public test numbers that payment providers publish.
