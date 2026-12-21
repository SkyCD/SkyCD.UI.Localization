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

        Assert.Equal("Tik skaitomas, Archive", localizer.FormatFlags(Sample.Both, "example.flags.", culture));
        Assert.Equal("Nėra", localizer.FormatFlags(Sample.None, "example.flags.", culture));
        Assert.Equal("Tik skaitomas; High bit", localizer.ForNamespace("example")
            .FormatFlags(Sample.ReadOnly | Sample.HighBit, "flags.", culture, "; "));
    }

    [Fact]
    public void PreservesUnknownBitsAndSignedWidth()
    {
        Assert.Equal("First, High, 0x4", EnumLocalization.FormatFlags((Signed)unchecked((sbyte)0x85), "", _ => null));
        Assert.Equal("0", EnumLocalization.FormatFlags((Signed)0, "", _ => null));
        Assert.Equal("Read only, High bit, 0x8", EnumLocalization.FormatFlags(
            Sample.ReadOnly | Sample.HighBit | (Sample)8, "", _ => null));
    }

    [Fact]
    public void FormatsNamedCompositeWhenIndividualMembersAreMissing()
    {
        Assert.Equal("Pair", EnumLocalization.FormatFlags(Composite.Pair, "", _ => null));
    }

    [Fact]
    public void RejectsNonFlagsEnums()
    {
        Assert.Throws<ArgumentException>(() => EnumLocalization.FormatFlags(DayOfWeek.Monday, "", _ => null));
    }
}
