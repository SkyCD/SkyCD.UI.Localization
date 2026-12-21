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
        Assert.Equal(new[] { "First", "High", "0x4" }, EnumLocalization.GetFlagNames((Signed)unchecked((sbyte)0x85), "", _ => null));
        Assert.Equal(new[] { "0" }, EnumLocalization.GetFlagNames((Signed)0, "", _ => null));
        Assert.Equal(new[] { "Read only", "High bit", "0x8" }, EnumLocalization.GetFlagNames(
            Sample.ReadOnly | Sample.HighBit | (Sample)8, "", _ => null));
    }

    [Fact]
    public void ReturnsNamedCompositeWhenIndividualMembersAreMissing()
    {
        Assert.Equal(new[] { "Pair" }, EnumLocalization.GetFlagNames(Composite.Pair, "", _ => null));
    }

    [Fact]
    public void RejectsNonFlagsEnums()
    {
        Assert.Throws<ArgumentException>(() => EnumLocalization.GetFlagNames(DayOfWeek.Monday, "", _ => null));
    }
}
