using System;
using System.Globalization;
using Xunit;

namespace SkyCD.UI.Localization.Tests;

public sealed class EnumLocalizationTests
{
    [Flags]
    private enum Sample : ulong
    {
        None = 0,
        ReadOnly = 1,
        Archive = 2,
        Both = ReadOnly | Archive,
        HighBit = 1UL << 63,
    }

    [Flags]
    private enum Signed : sbyte
    {
        First = 1,
        High = -128,
    }

    [Flags]
    private enum Composite : byte
    {
        First = 1,
        Pair = 3,
    }

    [Fact]
    public void ServiceTranslatesFlagsWithCultureAndEnglishFallback()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        localizer.Register("example", culture => culture switch
        {
            "en" => "flags:\n  read_only: Read-only\n  archive: Archive\n  none: None",
            "lt" => "flags:\n  read_only: Tik skaitomas\n  none: Nėra",
            _ => null,
        });
        var culture = CultureInfo.GetCultureInfo("lt-LT");

        Assert.Equal(new[] { "Tik skaitomas", "Archive" }, localizer.GetFlagNames(Sample.Both, "example.flags.", culture));
        Assert.Equal(new[] { "Nėra" }, localizer.GetFlagNames(Sample.None, "example.flags.", culture));
        Assert.Equal(new[] { "Tik skaitomas", "High bit" }, localizer.ForNamespace("example")
            .GetFlagNames(Sample.ReadOnly | Sample.HighBit, "flags.", culture));
    }

    [Fact]
    public void PreservesUnknownBitsAndSignedWidth()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        Assert.Equal(new[] { "First", "High", "0x4" }, localizer.GetFlagNames((Signed)unchecked((sbyte)0x85), "example.flags."));
        Assert.Equal(new[] { "0" }, localizer.GetFlagNames((Signed)0, "example.flags."));
        Assert.Equal(new[] { "Read only", "High bit", "0x8" }, localizer.GetFlagNames(
            Sample.ReadOnly | Sample.HighBit | (Sample)8, "example.flags."));
    }

    [Fact]
    public void ReturnsNamedCompositeWhenIndividualMembersAreMissing()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        Assert.Equal(new[] { "Pair" }, localizer.GetFlagNames(Composite.Pair, "example.flags."));
    }

    [Fact]
    public void RejectsNonFlagsEnums()
    {
        var localizer = new LocalizationService(languageDirectory: string.Empty);
        Assert.Throws<ArgumentException>(() => localizer.GetFlagNames(DayOfWeek.Monday, "example.flags."));
    }
}
