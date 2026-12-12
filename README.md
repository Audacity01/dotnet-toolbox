# DotnetToolbox

A growing collection of reusable .NET utility classes and extension methods. Built for real-world use.

## Installation
Clone and reference the project, or copy what you need.

## What's Inside
- **StringExtensions** — ToSlug
- **DateTimeHelpers** — ToRelativeTime, BusinessDaysBetween
- **NumberExtensions** — ToOrdinal
- **FileUtils** — FormatFileSize
- **ValidationHelper** — Luhn check (IsValidCreditCard)
- **JsonHelper** — Merge two JSON objects
- **MathHelper** — Factorial, GCD/LCM, prime check
- **Retry** — Retry logic for sync and async
- **Result\<T\>** — Railway-oriented error handling (Ok/Fail, Map, Bind)

## Usage

```csharp
using DotnetToolbox.Extensions;

var slug = "Hello World! This is a test.".ToSlug();
// hello-world-this-is-a-test
```
