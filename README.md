# SkyCD.UI.Localization

A .NET 10 library for YAML translation catalogs, language packs, and Avalonia translation bindings. It is available on the SkyCD GitHub Packages NuGet feed.

Register your application's embedded catalogs with `LocalizationService.Current.RegisterEmbeddedCoreCatalog` before loading its XAML. Use the `Translate` markup extension from the `SkyCD.UI.Localization` namespace to bind labels to translation keys. Component and application catalogs are supplied by their owners.
