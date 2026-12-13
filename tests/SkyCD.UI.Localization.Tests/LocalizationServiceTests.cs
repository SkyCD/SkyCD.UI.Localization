using System.Globalization;
using Xunit;

namespace SkyCD.UI.Localization.Tests;

public sealed class LocalizationServiceTests
{
    [Fact]
    public void RegistersConsumerCatalogWithoutComponentDefaults()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        var english = CultureInfo.GetCultureInfo("en");

        localizer.Register("core", culture => culture == "en" ? "example:\n  greeting: Welcome" : null);

        Assert.Equal("Welcome", localizer.Get("core.example.greeting", english));
        Assert.Equal("core.common.cancel", localizer.Get("core.common.cancel", english));
    }
}
