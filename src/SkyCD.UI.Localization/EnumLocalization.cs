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
    /// <summary>Returns translated flag names in ascending bit order.</summary>
    public static string[] GetFlagNames<TEnum>(this ILocalizationService localizer, TEnum value, string keyPrefix,
        CultureInfo? culture = null) where TEnum : struct, Enum =>
        GetFlagEntries(value, keyPrefix)
            .Select(entry => entry.Key is null ? entry.Fallback :
                Resolve(entry.Key, entry.Fallback, localizer.Get(entry.Key, culture)))
            .ToArray();

    /// <summary>Returns translated flag names in ascending bit order within a namespace.</summary>
    public static string[] GetFlagNames<TEnum>(this ILocalizationScope localizer, TEnum value, string keyPrefix,
        CultureInfo? culture = null) where TEnum : struct, Enum =>
        GetFlagEntries(value, keyPrefix)
            .Select(entry => entry.Key is null ? entry.Fallback :
                Resolve(entry.Key, entry.Fallback, localizer.Get(entry.Key, culture)))
            .ToArray();

    private static IEnumerable<(string? Key, string Fallback)> GetFlagEntries<TEnum>(TEnum value, string keyPrefix)
        where TEnum : struct, Enum
    {
        ArgumentNullException.ThrowIfNull(keyPrefix);
        if (!typeof(TEnum).IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            throw new ArgumentException("The enum type must have the Flags attribute.", nameof(value));
        }

        var mask = ToBits(value);
        var members = GetNamedMembers<TEnum>();
        if (mask == 0)
        {
            var zero = members.FirstOrDefault(member => member.Bits == 0);
            yield return zero.Name is null ? (null, "0") : GetEntry(zero.Name, keyPrefix);
            yield break;
        }

        var (selected, remaining) = SelectFlagMembers(mask, members);
        foreach (var member in selected.OrderBy(member => member.Bits))
        {
            yield return GetEntry(member.Name, keyPrefix);
        }

        if (remaining != 0)
        {
            yield return (null, "0x" + remaining.ToString("X", CultureInfo.InvariantCulture));
        }
    }

    private static (string Name, ulong Bits)[] GetNamedMembers<TEnum>() where TEnum : struct, Enum =>
        Enum.GetNames<TEnum>()
            .Select(name => (Name: name, Bits: ToBits(Enum.Parse<TEnum>(name))))
            .DistinctBy(member => member.Bits)
            .ToArray();

    private static (List<(string Name, ulong Bits)> Selected, ulong Remaining) SelectFlagMembers(
        ulong mask, (string Name, ulong Bits)[] members)
    {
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

        return (selected, remaining);
    }

    private static ulong ToBits<TEnum>(TEnum value) where TEnum : struct, Enum =>
        ulong.Parse(value.ToString("X"), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static (string Key, string Fallback) GetEntry(string name, string keyPrefix)
    {
        var memberKey = JsonNamingPolicy.SnakeCaseLower.ConvertName(name);
        var readable = memberKey.Replace('_', ' ');
        return (keyPrefix + memberKey, char.ToUpperInvariant(readable[0]) + readable[1..]);
    }

    private static string Resolve(string key, string fallback, string translation) =>
        string.IsNullOrEmpty(translation) || string.Equals(translation, key, StringComparison.Ordinal)
            ? fallback
            : translation;
}
