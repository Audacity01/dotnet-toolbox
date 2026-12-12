# Contributing

Thanks for taking the time to help. Bug reports and small, focused pull requests are welcome.

**Prerequisites:** the .NET 10 SDK or later (`global.json` rolls forward to newer SDKs).

```bash
dotnet build --configuration Release   # warnings are errors
dotnet test --configuration Release    # fails below 90% line or branch coverage
dotnet format                          # fix formatting; CI runs `dotnet format --verify-no-changes`
```

**Commits and pull requests** use [Conventional Commits](https://www.conventionalcommits.org/):
`feat`, `fix`, `docs`, `test`, `refactor`, `build`, `ci`, `chore`, with `!` for breaking changes.
Pull requests are squash-merged, so the PR title becomes the commit message.

**Pull request checklist**

- [ ] Tests cover the change, including a regression test for any bug fix.
- [ ] Public API changes are reflected in `src/DotnetToolbox/PublicAPI.Unshipped.txt` (the build tells you what to add).
- [ ] New public members have XML docs.
- [ ] `CHANGELOG.md` has an entry under `[Unreleased]`.
- [ ] A new helper fills a gap the BCL does not cover (see "Why this exists next to the BCL" in the README).

**Releasing (maintainer):** move the entries in `PublicAPI.Unshipped.txt` to `PublicAPI.Shipped.txt`, give the
`[Unreleased]` changelog section a version and date, merge, then push a `vX.Y.Z` tag. `release.yml` builds,
tests, creates the GitHub Release and, if the `NUGET_API_KEY` secret is set, publishes to NuGet.
