# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

Planned as 1.0.0, the first release published to NuGet as `Audacity01.DotnetToolbox`. Before this the code
was an unversioned collection of helpers; the README's "What was removed and why" section maps every
removed member to its replacement.

### Added

- `BusinessDays.Between` overload that excludes holidays.
- `ToSlug(maxLength)`, which cuts at a word boundary.
- `Luhn.ComputeCheckDigit`.
- `JsonArrayMergeMode.Concat` for `JsonMerge`.
- `RetryOptions` with exponential backoff, full jitter, `ShouldRetry`, `OnRetry` and an injectable `TimeProvider`.
- `Result<T>.Switch`, `TryGetValue` and `ToString`.
- `IntegerMath` methods are generic over `IBinaryInteger<T>`, so they work for `long`, `Int128` and `BigInteger`.
- Package metadata, SourceLink, symbol packages, MinVer versioning and public API tracking.

### Changed

- Helpers are grouped by area: `DotnetToolbox.Text`, `.Time`, `.Formatting`, `.Validation`, `.Json`,
  `.Results`, `.Numerics` and `.Resilience`.
- Targets .NET 10 (`net10.0`), is trimming- and AOT-compatible, and documents every public member.
- `ToRelativeTime` reads the clock through `TimeProvider` and prints "5 minutes ago" / "in 2 days".
- `BusinessDays.Between` takes `DateOnly`, runs in constant time and is negative for reversed ranges.
- `IntegerMath.IsPrime` uses a deterministic Miller-Rabin test for every value up to `ulong.MaxValue`, so a
  prime near `long.MaxValue` takes microseconds instead of seconds of trial division.
- `FileSize.Format` (was `FormatFileSize`) uses IEC labels (KiB) by default and supports SI units (kB).
- `Luhn.IsValid` (was `IsValidCreditCard`) no longer enforces card-number lengths.
- `JsonMerge.Merge` (was `JsonHelper.Merge`) merges nested objects and never modifies its inputs.
- `Result.Fail` requires a message; `Value` throws on a failure; `Match` returns a value.

### Fixed

- `ToSlug` removed accented letters instead of their accents ("Crème" became "crme").
- `ToRelativeTime` compared UTC values with local time and said "just now" for every future date.
- `ToOrdinal` returned "0" and "-1" without a suffix.
- `FormatFileSize` printed 1,048,575 bytes as "1024 KB", stopped at TB and did not scale negative sizes.
- `IsValidCreditCard` accepted non-ASCII digits.
- `LCM` overflowed for large inputs and threw for `LCM(0, 0)`; `Factorial` wrapped around above 20;
  `IsPrime(int.MaxValue)` returned false.
- `Retry` used a linear delay and reset the stack trace of the final exception.

### Removed

- Helpers that duplicate the BCL: `Chunk`, `Shuffle`, `RandomElement`, `Clamp`, `Guard`, `IsValidIpAddress`,
  the Base64 wrappers, `HttpHelper`, `EnumHelper`, `HashMd5` and the other `CryptoHelper` members.
- Helpers outside the library's scope, including `SimpleConfig`, `StopwatchHelper`, the date and dictionary
  extensions, the file helpers, `JsonHelper.Serialize/Deserialize`, and the statistics helpers.
- The synchronous `Retry.Execute` overloads.

[Unreleased]: https://github.com/Audacity01/dotnet-toolbox/commits/main
