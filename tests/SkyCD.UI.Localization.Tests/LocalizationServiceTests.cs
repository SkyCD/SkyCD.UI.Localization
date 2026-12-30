using System.Globalization;
using System.IO;
using Xunit;

namespace SkyCD.UI.Localization.Tests;

public sealed class LocalizationServiceTests
{
    [Fact]
    public void I18Next_ResolvesDottedKeysThroughTheRegisteredNamespace()
    {
        var service = new LocalizationService();
        service.Register("plugins.example", language => language == "en" ? "description: Catalog" : null);

        var key = service.GetI18NextKey("plugins.example.description");

        Assert.Equal("plugins.example:description", key);
        Assert.Equal("Catalog", service.I18Next.T(key!));
        Assert.Null(service.GetI18NextKey("unregistered.description"));
    }

    [Fact]
    public void RegistersConsumerCatalogWithoutComponentDefaults()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        var english = CultureInfo.GetCultureInfo("en");

        localizer.Register("core", culture => culture == "en" ? "example:\n  greeting: Welcome" : null);

        Assert.Equal("Welcome", localizer.Get("core.example.greeting", english));
        Assert.Equal("core.common.cancel", localizer.Get("core.common.cancel", english));
    }

    [Fact]
    public void LanguagePackResolvesBeforeCatalogRegistrationAndFallsBackAfterRegistration()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var english = directory.CreateSubdirectory("en");
            File.WriteAllText(Path.Combine(english.FullName, "override.yaml"), "example:\n  greeting: 'Hello {9}'");
            var localizer = new LocalizationService(directory.FullName);
            Assert.Equal("Hello {9}", localizer.Get("core.example.greeting", CultureInfo.GetCultureInfo("en")));

            localizer.Register("core", culture => culture == "en" ? "example:\n  greeting: 'Welcome {0}'" : null);

            Assert.Equal("Welcome Alex", localizer.Format("core.example.greeting", "Alex"));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void EmbeddedCatalogsOverrideSharedKeysAndKeepOtherDefaults()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        var assembly = typeof(LocalizationServiceTests).Assembly;
        var english = CultureInfo.GetCultureInfo("en");

        localizer.RegisterEmbeddedCoreCatalog(assembly, "SkyCD.UI.Localization.Tests.Catalogs.Defaults.");
        localizer.RegisterEmbeddedCoreCatalog(assembly, "SkyCD.UI.Localization.Tests.Catalogs.Application.");

        Assert.Equal("Application", localizer.Get("core.example.primary", english));
        Assert.Equal("Other", localizer.Get("core.example.secondary", english));
    }
}
