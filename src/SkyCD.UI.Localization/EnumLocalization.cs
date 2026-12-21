using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace SkyCD.UI.Localization;

/// <summary>Translates flags enum members using a key prefix and their snake_case names.</summary>
public static class EnumLocalization
{
    public static string FormatFlags<TEnum>(this ILocalizationService localizer, TEnum value, string keyPrefix,
        CultureInfo? culture = null, string separator = ", ") where TEnum : struct, Enum =>
        FormatFlags(value, keyPrefix, key => localizer.Get(key, culture), separator);

    public static string FormatFlags<TEnum>(this ILocalizationScope localizer, TEnum value, string keyPrefix,
        CultureInfo? culture = null, string separator = ", ") where TEnum : struct, Enum =>
        FormatFlags(value, keyPrefix, key => localizer.Get(key, culture), separator);

    /// <summary>
    /// Formats individual named flags in ascending bit order. Composite members can identify otherwise
    /// unnamed combinations. Unrecognized bits are appended in hexadecimal and missing translations
    /// fall back to readable member names. The prefix includes any separator before the member name.
    /// </summary>
    public static string FormatFlags<TEnum>(TEnum value, string keyPrefix, Func<string, string?> resolveName,
        string separator = ", ") where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(keyPrefix);
        ArgumentNullException.ThrowIfNull(resolveName);
        if (!typeof(TEnum).IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            throw new ArgumentException("The enum type must have the Flags attribute.", nameof(value));
        }

        var mask = ToBits(value);
        var members = Enum.GetNames<TEnum>()
            .Select(name => (Name: name, Bits: ToBits(Enum.Parse<TEnum>(name))))
            .DistinctBy(member => member.Bits)
            .ToArray();
        if (mask == 0)
        {
            var zero = members.FirstOrDefault(member => member.Bits == 0);
            return zero.Name is null ? "0" : Translate(zero.Name, keyPrefix, resolveName);
        }

        var remaining = mask;
        var selected = new List<(string Name, ulong Bits)>();
        foreach (var member in members.Where(member => BitOperations.IsPow2(member.Bits)))
        {
            if ((remaining & member.Bits) == member.Bits)
            {
                selected.Add(member);
                remaining &= ~member.Bits;
            }
        }

        // Use a named composite when it covers bits that have no individual member.
        foreach (var member in members.Where(member => BitOperations.PopCount(member.Bits) > 1)
                     .OrderByDescending(member => BitOperations.PopCount(member.Bits)))
        {
            if ((mask & member.Bits) == member.Bits && (remaining & member.Bits) != 0)
            {
                selected.RemoveAll(flag => (flag.Bits & member.Bits) == flag.Bits);
                selected.Add(member);
                remaining &= ~member.Bits;
            }
        }

        var names = selected.OrderBy(member => member.Bits)
            .Select(member => Translate(member.Name, keyPrefix, resolveName)).ToList();
        if (remaining != 0)
        {
            names.Add("0x" + remaining.ToString("X", CultureInfo.InvariantCulture));
        }

        return string.Join(separator, names);
    }

    private static ulong ToBits<TEnum>(TEnum value) where TEnum : struct, Enum =>
        ulong.Parse(value.ToString("X"), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static string Translate(string name, string keyPrefix, Func<string, string?> resolveName)
    {
        var memberKey = JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
        var key = keyPrefix + memberKey;
        var translated = resolveName(key);
        if (!string.IsNullOrEmpty(translated) && !string.Equals(translated, key, StringComparison.Ordinal))
        {
            return translated;
        }

        var readable = memberKey.Replace('_', ' ');
        return char.ToUpperInvariant(readable[0]) + readable[1..];
    }
}
