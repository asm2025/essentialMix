# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

`essentialMix` is a family of general-purpose .NET utility libraries (extension methods, helpers, collections, threading primitives, data access helpers, patterns), each published as its own NuGet package. There is no README; package metadata lives in each `.csproj`.

## Build

Requires the .NET 10 SDK (`LangVersion` 14.0). Solution: `essentialMix.sln`.

```bash
dotnet build essentialMix.sln                      # Debug, all projects
dotnet build essentialMix/essentialMix.csproj      # single project
dotnet build essentialMix.sln -c Release           # Release also packs (GeneratePackageOnBuild)
```

- Output goes to the shared `bin\$(Configuration)\$(Platform)\$(TargetFramework)\` at the repo root, not per-project `bin` folders (`AppendTargetFrameworkToOutputPath` is false).
- Release builds write `.nupkg`/`.snupkg` files to `nuget\` at the repo root (`PackageOutputPath=$(SolutionDir)nuget`). Building a single project outside the solution leaves `$(SolutionDir)` empty, so pack through the solution.
- `publish.bat <apiKey>` pushes every `nuget\*.nupkg` to nuget.org. Do not run it unless explicitly asked.
- `Directory.Build.targets` blanks `CodeAnalysisRuleSet` because `MinimumRecommendedRules.ruleset` (still referenced in every csproj) no longer ships with the .NET 10 SDK. Leave both as they are.

## Tests

There is no unit test project and no `dotnet test` target. Testing is manual:

- `Test.App` (WinExe, `net10.0-windows`, Windows only) has a `Main` in `Test.App/Program.cs` with a long list of commented-out `TestXxx()` calls grouped by `#region`. To exercise something, uncomment the relevant call (or add a new `TestXxx` method) and run:
  ```bash
  dotnet run --project Test.App/Test.App.csproj
  ```
- `Test.Common` holds shared fake-data generators (Bogus) and models used by `Test.App`.

## Architecture

All library projects reference the core `essentialMix` project, which itself only depends on `essentialMix.Exceptions`. Dependency layers:

- **Leaf (no project references):** `essentialMix.Exceptions`, `essentialMix.Logging`, `essentialMix.Messaging`, `essentialMix.Json.Abstraction`.
- **Core:** `essentialMix` (multi-targets `netstandard2.0;net10.0`, `AllowUnsafeBlocks`). Holds most of the code: `Extensions/`, `Helpers/`, `Collections/`, `Comparers/`, `Patterns/`, `IO/`, `Reflection/`, `Threading/`, `Text/`, `Web/`, plus vendored third-party code under `Other/`.
- **Feature libraries on core:** `Collections`, `Compression`, `Cryptography` (also uses Collections), `Threading` (uses Collections), `Drawing`, `Network`, `Extensions.Configuration`, `Newtonsoft` (implements `Json.Abstraction`), `Template` (uses Newtonsoft), `RabbitMQ` (uses Messaging + Newtonsoft + Extensions.Configuration), `Windows` (uses Drawing + Threading).
- **Data:** `essentialMix.Data` (core + Logging) is the provider-agnostic layer; `Data.MSSQL`, `Data.MySql`, `Data.Odbc`, `Data.Oracle`, `Data.SQLite` are thin provider-specific packages on top of it. MSSQL and Oracle target `netstandard2.1;net10.0`; the other providers target `netstandard2.0`.

Most libraries target `netstandard2.0` only, so new code must compile there: no APIs newer than netstandard2.0 unless guarded (`#if NET...`) in a multi-targeted project. Obsolete-API warnings needed for netstandard2.0 compatibility are suppressed via `NoWarn` (`SYSLIB00xx`, `CA1416`, `CA2022`) and the shared `GlobalSuppressions.cs` at the root, which is linked into every project.

Namespaces follow folders under the project's root namespace (for example `essentialMix.Extensions`, `essentialMix.Threading.Patterns.ProducerConsumer`). Types with framework name clashes (such as `essentialMix.Threading.AutoResetEvent`) need `using` aliases at the call site. Public APIs use `JetBrains.Annotations` (`[NotNull]`, `[CanBeNull]`, and so on).

## Versioning and release

All packable projects share one version, and it is bumped by hand in **every** `.csproj` together:
- `AssemblyVersion`, `Version`, `PackageVersion`: the same `17.0.x.0` value.
- `FileVersion`: the release date as `yy.MM.dd` (for example `26.11.11`).

Shared `Microsoft.Extensions.*` / `System.*` package versions are kept in sync across projects in the same pass. Keep all csproj files consistent when changing version or package metadata.

The working branch is `stage`.
