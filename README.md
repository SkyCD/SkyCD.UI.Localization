[![License](https://img.shields.io/github/license/SkyCD/SkyCD.UI.Localization?style=flat-square&label=license&color=blue&logo=opensourceinitiative&logoColor=white)](https://github.com/SkyCD/SkyCD.UI.Localization/blob/main/LICENSE)
[![Release](https://img.shields.io/github/v/tag/SkyCD/SkyCD.UI.Localization?style=flat-square&sort=semver&logo=github&logoColor=white&label=release&color=brightgreen)](https://github.com/SkyCD/SkyCD.UI.Localization/releases)
[![Build](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.UI.Localization/package.yml?style=flat-square&branch=main&logo=github&logoColor=white&label=build)](https://github.com/SkyCD/SkyCD.UI.Localization/actions/workflows/package.yml?branch=main)
[![NuGet downloads](https://img.shields.io/nuget/dt/SkyCD.UI.Localization?style=flat-square&logo=nuget&logoColor=white&label=NuGet%20downloads)](https://www.nuget.org/packages/SkyCD.UI.Localization)
[![.NET](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FSkyCD%2FSkyCD.UI.Localization%2Fmain%2Fsrc%2FSkyCD.UI.Localization%2FSkyCD.UI.Localization.csproj&query=%2F%2FTargetFramework%5B1%5D&label=.NET&color=512BD4&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/core/versions/)

# SkyCD.UI.Localization

SkyCD.UI.Localization stores an application's interface text in YAML catalogs and shows each user the
right language. When a text is missing in the user's language, the library falls back to that culture's
parent cultures and then to English. One service holds the catalogs of a program and its modules, and
with [Avalonia](https://github.com/AvaloniaUI/Avalonia) open windows update when the language changes.

## Why this library?

- It stands alone: the project file `src/SkyCD.UI.Localization/SkyCD.UI.Localization.csproj` has no
  reference to an application or to a plugin SDK, so any program can keep its own text in YAML catalogs
  and read it through this service.
- Avalonia matters only to `TranslateExtension`, the one file under `src/` that uses it, so a plain
  lookup pulls no UI framework into a console program or a service.
- The i18next engine stays private behind the service and the catalog types, so a consumer registers
  its own namespaces and reads translated strings without reaching the parser that produced them.
- Translation failures never throw at the caller: a provider that throws or serves unparsable YAML
  falls back to the catalog it replaced, and an unknown key comes back as the key itself.

## Installation

### From the SkyCD NuGet feed

The package publishes to GitHub Packages on every `v*` tag. GitHub Packages needs a token with
`read:packages` scope even for public packages, and restore needs a package source mapping entry
for `SkyCD.*` next to the new source, or it still fails.

```powershell
dotnet nuget add source https://nuget.pkg.github.com/SkyCD/index.json --name skycd
dotnet add package SkyCD.UI.Localization --version 0.1.0-alpha.6
```

### From source

The repository restores entirely from nuget.org, so no feed token is needed to build it with the
current .NET SDK. Then add `artifacts` as a local NuGet feed and reference `SkyCD.UI.Localization`.

```sh
git clone https://github.com/SkyCD/SkyCD.UI.Localization
cd SkyCD.UI.Localization
dotnet restore SkyCD.UI.Localization.slnx --locked-mode
dotnet pack src/SkyCD.UI.Localization -c Release -o artifacts
```

## Usage

Catalogs are flat or nested YAML; lookups address a `<namespace>.<key>` string.

```csharp
using System.Globalization;
using SkyCD.UI.Localization;

var localizer = new LocalizationService(languageDirectory: string.Empty);
localizer.Register("core", culture => culture == "en" ? "example:\n  greeting: Welcome {0}" : null);

var english = CultureInfo.GetCultureInfo("en");
string welcome = localizer.Get("core.example.greeting", english);   // "Welcome {0}"
string greeting = localizer.Format("core.example.greeting", "Alex"); // "Welcome Alex"
string missing = localizer.Get("core.common.cancel", english);      // "core.common.cancel"

LocalizationService.Current.RegisterPluginNamespace("demo", "plugins.demo");
ILocalizationScope scope = LocalizationService.Current.ForPlugin("demo");
string title = scope.Get("ui.title"); // from the plugins.demo namespace

localizer.SetLanguage("lt");          // switches cultures and refreshes UI bindings
foreach (LanguagePack pack in localizer.GetAvailableLanguages())
    Console.WriteLine($"{pack.Flag} {pack.DisplayName} ({pack.CultureCode})");
```

```xml
<!-- AXAML: the extension builds a one-way binding against LocalizationService.Current -->
<Window xmlns="https://github.com/avaloniaui"
        xmlns:loc="clr-namespace:SkyCD.UI.Localization;assembly=SkyCD.UI.Localization">
    <Button Content="{loc:Translate core.toolbar.save, StripMnemonic=True}" />
</Window>
```

`Get` and `Format` throw on a null or blank key, and a template that fails to format falls back down the
culture chain, logs one `Trace` warning per bad template and finally answers with the key itself, never
null. `SetCulture` sets the process-wide current and default thread cultures and raises `PropertyChanged`,
which refreshes live Avalonia bindings; the registry is lock-guarded. `Register` swaps a namespace provider
atomically and keeps the previous one as a fallback, `RegisterEmbeddedCoreCatalog` merges embedded YAML into
`core`, and `StripMnemonic=True` (`MnemonicText.Strip`) drops `_` and `&` access-key markers.

## Testing & Quality

CI runs these steps in order on one `ubuntu-latest` runner after the pinned .NET SDK is installed:

```sh
dotnet restore SkyCD.UI.Localization.slnx --locked-mode
dotnet format SkyCD.UI.Localization.slnx --verify-no-changes --no-restore --verbosity minimal
dotnet test SkyCD.UI.Localization.slnx -c Release --no-restore
dotnet pack src/SkyCD.UI.Localization -c Release --no-build -o artifacts
```

The library project declares five direct packages: `Avalonia` 12.1.6, `YamlDotNet` 18.1.0,
`SmartFormat` 3.6.2, `I18Next.Net` 2.0.0 and `I18Next.Net.Yaml` 2.0.0. `Directory.Build.props` sets
`RestorePackagesWithLockFile` and both projects commit a
`packages.lock.json`, which makes the `--locked-mode` restore reproducible; there is no `global.json`. On
a `v*` tag an extra gate checks that the tag matches `PackageVersion` before the package is published.
`tests/SkyCD.UI.Localization.Tests` uses xunit.v3 with three tests: catalog registration with key
fallback, language pack resolution with fallback after explicit registration, and embedded catalog merge.
Both projects set `Nullable` and enable no warnings-as-errors, so `.editorconfig` is the style gate.

## Contributing

- Report a bug at https://github.com/SkyCD/SkyCD.UI.Localization/issues/new with the package version,
  the OS, and a minimal repro; for app-level symptoms use https://github.com/SkyCD/SkyCD/issues.
- Open an issue first if none covers your fix, then branch from `main` as
  `<issue>-<short-slug>`, one issue per branch.
- Commit messages begin with `[<issue-number>]`, for example `[6] Remove the plugin SDK dependency`.
- PRs target `main`, start with `Fixes #<issue-number>: <issue title>`, list the `Testing & Quality`
  commands you ran, and pass `dotnet format SkyCD.UI.Localization.slnx --verify-no-changes`.
- New NuGet dependencies must pass the SkyCD license gate (permissive licenses only; GPL/LGPL/AGPL,
  SSPL-1.0 and CC-BY-NC are rejected): https://github.com/SkyCD/SkyCD/blob/main/docs/legal/dependency-policy.md.

Licensed under the BSD-2-Clause license in `LICENSE`.

## Third-party licenses

| Component | Role here | License | Upstream |
| --- | --- | --- | --- |
| [Avalonia](https://github.com/AvaloniaUI/Avalonia) | the UI framework behind `TranslateExtension` | MIT | AvaloniaUI/Avalonia |
| [YamlDotNet](https://github.com/aaubry/YamlDotNet) | reads the catalog YAML | MIT | aaubry/YamlDotNet |
| [SmartFormat](https://github.com/axuno/SmartFormat) | argument substitution in `Format` | MIT | axuno/SmartFormat |
| [I18Next.Net](https://github.com/DarkLiKally/I18Next.Net) | the translation engine and its YAML provider | Apache-2.0 | DarkLiKally/I18Next.Net |

Those four files are `licence.md` (AvaloniaUI/Avalonia), `LICENSE.txt` (aaubry/YamlDotNet), `LICENSE.md`
(axuno/SmartFormat) and `LICENSE` (DarkLiKally/I18Next.Net). The transitive `Avalonia.Remote.Protocol`,
`Avalonia.BuildServices` and `I18Next.Net.Abstractions` carry their parent's terms, while
[MicroCom](https://github.com/kekekeks/MicroCom) and [ZString](https://github.com/Cysharp/ZString) are
MIT; Avalonia also lists its own incorporated sources in `NOTICE.md`. Nothing else arrives:
`CultureFlags` builds a flag from regional-indicator code points, so the package embeds no artwork.
