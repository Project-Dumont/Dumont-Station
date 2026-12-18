// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Genetics.Systems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared.Genetics;

/// <summary>Lists and accesses the DNA's appearance fields.</summary>
public static class AppearanceGene
{
    public const string Name = nameof(UniqueIdentifiersData.EntityName);

    /// <summary>Maximum number of stacked marking layers a category can store.</summary>
    public const int MaxMarkingLayers = 6;

    /// <summary>
    /// Layered marking categories and the DNA field group that stores them.
    /// Slot 1 uses the base field, slots 2-6 append the slot number.
    /// </summary>
    public static readonly (string ColorGroup, string StyleName)[] MarkingLayerGroups =
    {
        ("HeadAccessoryColor", "HeadAccessoryStyle"),
        ("HeadMarkingColor", "HeadMarkingStyle"),
        ("BodyMarkingColor", "BodyMarkingStyle"),
        ("TailMarkingColor", "TailMarkingStyle"),
        ("SnoutColor", "SnoutStyle"),
    };

    /// <summary>
    /// Appearance fields are the string[] properties of the DNA. The table is
    /// explicit instead of reflected because the client sandbox forbids
    /// System.Reflection. Each entry owns its getter and setter, so Get/Set
    /// stay a single dictionary lookup.
    /// </summary>
    private static readonly (string Name, Func<UniqueIdentifiersData, string[]> Get, Action<UniqueIdentifiersData, string[]> Set)[] FieldTable =
    {
        (nameof(UniqueIdentifiersData.HairColorR), d => d.HairColorR, (d, v) => d.HairColorR = v),
        (nameof(UniqueIdentifiersData.HairColorG), d => d.HairColorG, (d, v) => d.HairColorG = v),
        (nameof(UniqueIdentifiersData.HairColorB), d => d.HairColorB, (d, v) => d.HairColorB = v),
        (nameof(UniqueIdentifiersData.SecondaryHairColorR), d => d.SecondaryHairColorR, (d, v) => d.SecondaryHairColorR = v),
        (nameof(UniqueIdentifiersData.SecondaryHairColorG), d => d.SecondaryHairColorG, (d, v) => d.SecondaryHairColorG = v),
        (nameof(UniqueIdentifiersData.SecondaryHairColorB), d => d.SecondaryHairColorB, (d, v) => d.SecondaryHairColorB = v),
        (nameof(UniqueIdentifiersData.BeardColorR), d => d.BeardColorR, (d, v) => d.BeardColorR = v),
        (nameof(UniqueIdentifiersData.BeardColorG), d => d.BeardColorG, (d, v) => d.BeardColorG = v),
        (nameof(UniqueIdentifiersData.BeardColorB), d => d.BeardColorB, (d, v) => d.BeardColorB = v),
        (nameof(UniqueIdentifiersData.SkinTone), d => d.SkinTone, (d, v) => d.SkinTone = v),
        (nameof(UniqueIdentifiersData.FurColorR), d => d.FurColorR, (d, v) => d.FurColorR = v),
        (nameof(UniqueIdentifiersData.FurColorG), d => d.FurColorG, (d, v) => d.FurColorG = v),
        (nameof(UniqueIdentifiersData.FurColorB), d => d.FurColorB, (d, v) => d.FurColorB = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColorR), d => d.HeadAccessoryColorR, (d, v) => d.HeadAccessoryColorR = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColorG), d => d.HeadAccessoryColorG, (d, v) => d.HeadAccessoryColorG = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColorB), d => d.HeadAccessoryColorB, (d, v) => d.HeadAccessoryColorB = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColorR), d => d.HeadMarkingColorR, (d, v) => d.HeadMarkingColorR = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColorG), d => d.HeadMarkingColorG, (d, v) => d.HeadMarkingColorG = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColorB), d => d.HeadMarkingColorB, (d, v) => d.HeadMarkingColorB = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColorR), d => d.BodyMarkingColorR, (d, v) => d.BodyMarkingColorR = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColorG), d => d.BodyMarkingColorG, (d, v) => d.BodyMarkingColorG = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColorB), d => d.BodyMarkingColorB, (d, v) => d.BodyMarkingColorB = v),
        (nameof(UniqueIdentifiersData.TailMarkingColorR), d => d.TailMarkingColorR, (d, v) => d.TailMarkingColorR = v),
        (nameof(UniqueIdentifiersData.TailMarkingColorG), d => d.TailMarkingColorG, (d, v) => d.TailMarkingColorG = v),
        (nameof(UniqueIdentifiersData.TailMarkingColorB), d => d.TailMarkingColorB, (d, v) => d.TailMarkingColorB = v),
        (nameof(UniqueIdentifiersData.SnoutColorR), d => d.SnoutColorR, (d, v) => d.SnoutColorR = v),
        (nameof(UniqueIdentifiersData.SnoutColorG), d => d.SnoutColorG, (d, v) => d.SnoutColorG = v),
        (nameof(UniqueIdentifiersData.SnoutColorB), d => d.SnoutColorB, (d, v) => d.SnoutColorB = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor2R), d => d.HeadAccessoryColor2R, (d, v) => d.HeadAccessoryColor2R = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor2G), d => d.HeadAccessoryColor2G, (d, v) => d.HeadAccessoryColor2G = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor2B), d => d.HeadAccessoryColor2B, (d, v) => d.HeadAccessoryColor2B = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor3R), d => d.HeadAccessoryColor3R, (d, v) => d.HeadAccessoryColor3R = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor3G), d => d.HeadAccessoryColor3G, (d, v) => d.HeadAccessoryColor3G = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor3B), d => d.HeadAccessoryColor3B, (d, v) => d.HeadAccessoryColor3B = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor2R), d => d.HeadMarkingColor2R, (d, v) => d.HeadMarkingColor2R = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor2G), d => d.HeadMarkingColor2G, (d, v) => d.HeadMarkingColor2G = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor2B), d => d.HeadMarkingColor2B, (d, v) => d.HeadMarkingColor2B = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor3R), d => d.HeadMarkingColor3R, (d, v) => d.HeadMarkingColor3R = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor3G), d => d.HeadMarkingColor3G, (d, v) => d.HeadMarkingColor3G = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor3B), d => d.HeadMarkingColor3B, (d, v) => d.HeadMarkingColor3B = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor2R), d => d.BodyMarkingColor2R, (d, v) => d.BodyMarkingColor2R = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor2G), d => d.BodyMarkingColor2G, (d, v) => d.BodyMarkingColor2G = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor2B), d => d.BodyMarkingColor2B, (d, v) => d.BodyMarkingColor2B = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor3R), d => d.BodyMarkingColor3R, (d, v) => d.BodyMarkingColor3R = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor3G), d => d.BodyMarkingColor3G, (d, v) => d.BodyMarkingColor3G = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor3B), d => d.BodyMarkingColor3B, (d, v) => d.BodyMarkingColor3B = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor2R), d => d.TailMarkingColor2R, (d, v) => d.TailMarkingColor2R = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor2G), d => d.TailMarkingColor2G, (d, v) => d.TailMarkingColor2G = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor2B), d => d.TailMarkingColor2B, (d, v) => d.TailMarkingColor2B = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor3R), d => d.TailMarkingColor3R, (d, v) => d.TailMarkingColor3R = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor3G), d => d.TailMarkingColor3G, (d, v) => d.TailMarkingColor3G = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor3B), d => d.TailMarkingColor3B, (d, v) => d.TailMarkingColor3B = v),
        (nameof(UniqueIdentifiersData.SnoutColor2R), d => d.SnoutColor2R, (d, v) => d.SnoutColor2R = v),
        (nameof(UniqueIdentifiersData.SnoutColor2G), d => d.SnoutColor2G, (d, v) => d.SnoutColor2G = v),
        (nameof(UniqueIdentifiersData.SnoutColor2B), d => d.SnoutColor2B, (d, v) => d.SnoutColor2B = v),
        (nameof(UniqueIdentifiersData.SnoutColor3R), d => d.SnoutColor3R, (d, v) => d.SnoutColor3R = v),
        (nameof(UniqueIdentifiersData.SnoutColor3G), d => d.SnoutColor3G, (d, v) => d.SnoutColor3G = v),
        (nameof(UniqueIdentifiersData.SnoutColor3B), d => d.SnoutColor3B, (d, v) => d.SnoutColor3B = v),
        (nameof(UniqueIdentifiersData.EyeColorR), d => d.EyeColorR, (d, v) => d.EyeColorR = v),
        (nameof(UniqueIdentifiersData.EyeColorG), d => d.EyeColorG, (d, v) => d.EyeColorG = v),
        (nameof(UniqueIdentifiersData.EyeColorB), d => d.EyeColorB, (d, v) => d.EyeColorB = v),
        (nameof(UniqueIdentifiersData.Gender), d => d.Gender, (d, v) => d.Gender = v),
        (nameof(UniqueIdentifiersData.HairStyle), d => d.HairStyle, (d, v) => d.HairStyle = v),
        (nameof(UniqueIdentifiersData.BeardStyle), d => d.BeardStyle, (d, v) => d.BeardStyle = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryStyle), d => d.HeadAccessoryStyle, (d, v) => d.HeadAccessoryStyle = v),
        (nameof(UniqueIdentifiersData.HeadMarkingStyle), d => d.HeadMarkingStyle, (d, v) => d.HeadMarkingStyle = v),
        (nameof(UniqueIdentifiersData.BodyMarkingStyle), d => d.BodyMarkingStyle, (d, v) => d.BodyMarkingStyle = v),
        (nameof(UniqueIdentifiersData.TailMarkingStyle), d => d.TailMarkingStyle, (d, v) => d.TailMarkingStyle = v),
        (nameof(UniqueIdentifiersData.SnoutStyle), d => d.SnoutStyle, (d, v) => d.SnoutStyle = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryStyle2), d => d.HeadAccessoryStyle2, (d, v) => d.HeadAccessoryStyle2 = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryStyle3), d => d.HeadAccessoryStyle3, (d, v) => d.HeadAccessoryStyle3 = v),
        (nameof(UniqueIdentifiersData.HeadMarkingStyle2), d => d.HeadMarkingStyle2, (d, v) => d.HeadMarkingStyle2 = v),
        (nameof(UniqueIdentifiersData.HeadMarkingStyle3), d => d.HeadMarkingStyle3, (d, v) => d.HeadMarkingStyle3 = v),
        (nameof(UniqueIdentifiersData.BodyMarkingStyle2), d => d.BodyMarkingStyle2, (d, v) => d.BodyMarkingStyle2 = v),
        (nameof(UniqueIdentifiersData.BodyMarkingStyle3), d => d.BodyMarkingStyle3, (d, v) => d.BodyMarkingStyle3 = v),
        (nameof(UniqueIdentifiersData.TailMarkingStyle2), d => d.TailMarkingStyle2, (d, v) => d.TailMarkingStyle2 = v),
        (nameof(UniqueIdentifiersData.TailMarkingStyle3), d => d.TailMarkingStyle3, (d, v) => d.TailMarkingStyle3 = v),
        (nameof(UniqueIdentifiersData.SnoutStyle2), d => d.SnoutStyle2, (d, v) => d.SnoutStyle2 = v),
        (nameof(UniqueIdentifiersData.SnoutStyle3), d => d.SnoutStyle3, (d, v) => d.SnoutStyle3 = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor4R), d => d.HeadAccessoryColor4R, (d, v) => d.HeadAccessoryColor4R = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor4G), d => d.HeadAccessoryColor4G, (d, v) => d.HeadAccessoryColor4G = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor4B), d => d.HeadAccessoryColor4B, (d, v) => d.HeadAccessoryColor4B = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor5R), d => d.HeadAccessoryColor5R, (d, v) => d.HeadAccessoryColor5R = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor5G), d => d.HeadAccessoryColor5G, (d, v) => d.HeadAccessoryColor5G = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor5B), d => d.HeadAccessoryColor5B, (d, v) => d.HeadAccessoryColor5B = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor6R), d => d.HeadAccessoryColor6R, (d, v) => d.HeadAccessoryColor6R = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor6G), d => d.HeadAccessoryColor6G, (d, v) => d.HeadAccessoryColor6G = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryColor6B), d => d.HeadAccessoryColor6B, (d, v) => d.HeadAccessoryColor6B = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryStyle4), d => d.HeadAccessoryStyle4, (d, v) => d.HeadAccessoryStyle4 = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryStyle5), d => d.HeadAccessoryStyle5, (d, v) => d.HeadAccessoryStyle5 = v),
        (nameof(UniqueIdentifiersData.HeadAccessoryStyle6), d => d.HeadAccessoryStyle6, (d, v) => d.HeadAccessoryStyle6 = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor4R), d => d.HeadMarkingColor4R, (d, v) => d.HeadMarkingColor4R = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor4G), d => d.HeadMarkingColor4G, (d, v) => d.HeadMarkingColor4G = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor4B), d => d.HeadMarkingColor4B, (d, v) => d.HeadMarkingColor4B = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor5R), d => d.HeadMarkingColor5R, (d, v) => d.HeadMarkingColor5R = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor5G), d => d.HeadMarkingColor5G, (d, v) => d.HeadMarkingColor5G = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor5B), d => d.HeadMarkingColor5B, (d, v) => d.HeadMarkingColor5B = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor6R), d => d.HeadMarkingColor6R, (d, v) => d.HeadMarkingColor6R = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor6G), d => d.HeadMarkingColor6G, (d, v) => d.HeadMarkingColor6G = v),
        (nameof(UniqueIdentifiersData.HeadMarkingColor6B), d => d.HeadMarkingColor6B, (d, v) => d.HeadMarkingColor6B = v),
        (nameof(UniqueIdentifiersData.HeadMarkingStyle4), d => d.HeadMarkingStyle4, (d, v) => d.HeadMarkingStyle4 = v),
        (nameof(UniqueIdentifiersData.HeadMarkingStyle5), d => d.HeadMarkingStyle5, (d, v) => d.HeadMarkingStyle5 = v),
        (nameof(UniqueIdentifiersData.HeadMarkingStyle6), d => d.HeadMarkingStyle6, (d, v) => d.HeadMarkingStyle6 = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor4R), d => d.BodyMarkingColor4R, (d, v) => d.BodyMarkingColor4R = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor4G), d => d.BodyMarkingColor4G, (d, v) => d.BodyMarkingColor4G = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor4B), d => d.BodyMarkingColor4B, (d, v) => d.BodyMarkingColor4B = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor5R), d => d.BodyMarkingColor5R, (d, v) => d.BodyMarkingColor5R = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor5G), d => d.BodyMarkingColor5G, (d, v) => d.BodyMarkingColor5G = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor5B), d => d.BodyMarkingColor5B, (d, v) => d.BodyMarkingColor5B = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor6R), d => d.BodyMarkingColor6R, (d, v) => d.BodyMarkingColor6R = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor6G), d => d.BodyMarkingColor6G, (d, v) => d.BodyMarkingColor6G = v),
        (nameof(UniqueIdentifiersData.BodyMarkingColor6B), d => d.BodyMarkingColor6B, (d, v) => d.BodyMarkingColor6B = v),
        (nameof(UniqueIdentifiersData.BodyMarkingStyle4), d => d.BodyMarkingStyle4, (d, v) => d.BodyMarkingStyle4 = v),
        (nameof(UniqueIdentifiersData.BodyMarkingStyle5), d => d.BodyMarkingStyle5, (d, v) => d.BodyMarkingStyle5 = v),
        (nameof(UniqueIdentifiersData.BodyMarkingStyle6), d => d.BodyMarkingStyle6, (d, v) => d.BodyMarkingStyle6 = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor4R), d => d.TailMarkingColor4R, (d, v) => d.TailMarkingColor4R = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor4G), d => d.TailMarkingColor4G, (d, v) => d.TailMarkingColor4G = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor4B), d => d.TailMarkingColor4B, (d, v) => d.TailMarkingColor4B = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor5R), d => d.TailMarkingColor5R, (d, v) => d.TailMarkingColor5R = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor5G), d => d.TailMarkingColor5G, (d, v) => d.TailMarkingColor5G = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor5B), d => d.TailMarkingColor5B, (d, v) => d.TailMarkingColor5B = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor6R), d => d.TailMarkingColor6R, (d, v) => d.TailMarkingColor6R = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor6G), d => d.TailMarkingColor6G, (d, v) => d.TailMarkingColor6G = v),
        (nameof(UniqueIdentifiersData.TailMarkingColor6B), d => d.TailMarkingColor6B, (d, v) => d.TailMarkingColor6B = v),
        (nameof(UniqueIdentifiersData.TailMarkingStyle4), d => d.TailMarkingStyle4, (d, v) => d.TailMarkingStyle4 = v),
        (nameof(UniqueIdentifiersData.TailMarkingStyle5), d => d.TailMarkingStyle5, (d, v) => d.TailMarkingStyle5 = v),
        (nameof(UniqueIdentifiersData.TailMarkingStyle6), d => d.TailMarkingStyle6, (d, v) => d.TailMarkingStyle6 = v),
        (nameof(UniqueIdentifiersData.SnoutColor4R), d => d.SnoutColor4R, (d, v) => d.SnoutColor4R = v),
        (nameof(UniqueIdentifiersData.SnoutColor4G), d => d.SnoutColor4G, (d, v) => d.SnoutColor4G = v),
        (nameof(UniqueIdentifiersData.SnoutColor4B), d => d.SnoutColor4B, (d, v) => d.SnoutColor4B = v),
        (nameof(UniqueIdentifiersData.SnoutColor5R), d => d.SnoutColor5R, (d, v) => d.SnoutColor5R = v),
        (nameof(UniqueIdentifiersData.SnoutColor5G), d => d.SnoutColor5G, (d, v) => d.SnoutColor5G = v),
        (nameof(UniqueIdentifiersData.SnoutColor5B), d => d.SnoutColor5B, (d, v) => d.SnoutColor5B = v),
        (nameof(UniqueIdentifiersData.SnoutColor6R), d => d.SnoutColor6R, (d, v) => d.SnoutColor6R = v),
        (nameof(UniqueIdentifiersData.SnoutColor6G), d => d.SnoutColor6G, (d, v) => d.SnoutColor6G = v),
        (nameof(UniqueIdentifiersData.SnoutColor6B), d => d.SnoutColor6B, (d, v) => d.SnoutColor6B = v),
        (nameof(UniqueIdentifiersData.SnoutStyle4), d => d.SnoutStyle4, (d, v) => d.SnoutStyle4 = v),
        (nameof(UniqueIdentifiersData.SnoutStyle5), d => d.SnoutStyle5, (d, v) => d.SnoutStyle5 = v),
        (nameof(UniqueIdentifiersData.SnoutStyle6), d => d.SnoutStyle6, (d, v) => d.SnoutStyle6 = v),
        (nameof(UniqueIdentifiersData.Height), d => d.Height, (d, v) => d.Height = v),
        (nameof(UniqueIdentifiersData.Width), d => d.Width, (d, v) => d.Width = v),
    };

    private static readonly Dictionary<string, (Func<UniqueIdentifiersData, string[]> Get, Action<UniqueIdentifiersData, string[]> Set)> FieldIndex =
        FieldTable.ToDictionary(entry => entry.Name, entry => (entry.Get, entry.Set));

    public static IEnumerable<string> Fields => FieldTable.Select(entry => entry.Name).Append(Name);
    public static bool Exists(string field) => field == Name || FieldIndex.ContainsKey(field);

    /// <summary>DNA style field of a layered category for the given slot.</summary>
    public static string MarkingStyleField(string colorGroup, int slot)
    {
        var styleName = MarkingLayerGroups.First(group => group.ColorGroup == colorGroup).StyleName;
        return slot <= 1 ? styleName : styleName + slot;
    }

    /// <summary>DNA color field of a layered category for the given slot and channel.</summary>
    public static string MarkingColorField(string colorGroup, int slot, char channel)
    {
        // C# 14 lowers direct string + char concatenation through
        // ReadOnlySpan<char>, which the client sandbox rejects. Materializing
        // the suffix first keeps string.Concat(string, string).
        var channelSuffix = channel.ToString();
        return slot <= 1 ? colorGroup + channelSuffix : colorGroup + slot + channelSuffix;
    }

    /// <summary>
    /// Identifies a layered-marking field and its slot. Returns null for
    /// fields that are not part of a layered category.
    /// </summary>
    public static (string ColorGroup, int Slot)? MarkingLayerInfo(string field)
    {
        foreach (var (colorGroup, styleName) in MarkingLayerGroups)
        {
            for (var slot = 1; slot <= MaxMarkingLayers; slot++)
            {
                if (field == MarkingStyleField(colorGroup, slot) ||
                    field == MarkingColorField(colorGroup, slot, 'R') ||
                    field == MarkingColorField(colorGroup, slot, 'G') ||
                    field == MarkingColorField(colorGroup, slot, 'B'))
                    return (colorGroup, slot);
            }
        }

        return null;
    }

    /// <summary>True when the field stores the marking style of a layered category.</summary>
    public static bool IsMarkingStyleField(string field)
        => field.Length > 0 && field[^1] is not ('R' or 'G' or 'B') && MarkingLayerInfo(field) is not null;

    /// <summary>Marking category a DNA field belongs to, if any.</summary>
    public static MarkingCategories? MarkingCategoryOfField(string field)
    {
        // Layered categories store their colours in the group fields
        // (e.g. BodyMarkingColor2R), so resolve the slot first.
        if (MarkingLayerInfo(field) is { } layer)
            return MarkingCategoryOfColorGroup(layer.ColorGroup);

        // Hair and facial hair are not layered: style and colour fields are
        // both named after their category (HairStyle, HairColorR, ...).
        if (field.StartsWith("Hair", StringComparison.Ordinal) ||
            field.StartsWith("SecondaryHair", StringComparison.Ordinal))
            return MarkingCategories.Hair;
        if (field.StartsWith("Beard", StringComparison.Ordinal))
            return MarkingCategories.FacialHair;

        return null;
    }

    public static MarkingCategories? MarkingCategoryOfColorGroup(string colorGroup)
    {
        foreach (var group in MarkingLayerGroups)
        {
            if (group.ColorGroup == colorGroup)
                return MarkingCategoryOfStyleName(group.StyleName);
        }

        return null;
    }

    private static MarkingCategories? MarkingCategoryOfStyleName(string field) => field switch
    {
        nameof(UniqueIdentifiersData.HairStyle) => MarkingCategories.Hair,
        nameof(UniqueIdentifiersData.BeardStyle) => MarkingCategories.FacialHair,
        nameof(UniqueIdentifiersData.HeadAccessoryStyle) => MarkingCategories.HeadTop,
        nameof(UniqueIdentifiersData.HeadMarkingStyle) => MarkingCategories.Head,
        nameof(UniqueIdentifiersData.BodyMarkingStyle) => MarkingCategories.Chest,
        nameof(UniqueIdentifiersData.TailMarkingStyle) => MarkingCategories.Tail,
        nameof(UniqueIdentifiersData.SnoutStyle) => MarkingCategories.Snout,
        _ => null
    };

    /// <summary>
    /// Whether the species can use a marking category at all. Mirrors the
    /// character editor: a species that lists a category with zero points
    /// forbids it (reptilians have Hair: 0), and a category without any
    /// marking available to the species is not shown either.
    /// </summary>
    public static bool SupportsMarkingCategory(
        string speciesId,
        MarkingCategories category,
        IPrototypeManager prototypes,
        IEnumerable<MarkingPrototypeInfo> markings)
    {
        if (!prototypes.TryIndex<SpeciesPrototype>(speciesId, out var species))
            return true; // Unknown species: do not hide anything.

        if (prototypes.TryIndex(species.MarkingPoints, out var points) &&
            points.Points.TryGetValue(category, out var budget) && budget.Points <= 0)
            return false;

        foreach (var info in markings)
        {
            if (!prototypes.TryIndex<MarkingPrototype>(info.MarkingPrototypeId, out var marking) ||
                marking.MarkingCategory != category)
                continue;

            if (marking.SpeciesRestrictions == null || marking.SpeciesRestrictions.Contains(speciesId))
                return true;
        }

        return false;
    }

    /// <summary>Whether a DNA field makes sense for the given species.</summary>
    public static bool IsFieldAvailableForSpecies(
        string field,
        string speciesId,
        IPrototypeManager prototypes,
        IEnumerable<MarkingPrototypeInfo> markings)
    {
        if (MarkingCategoryOfField(field) is not { } category)
            return true; // Name, gender, eye colour, height/width, skin tone.

        return SupportsMarkingCategory(speciesId, category, prototypes, markings);
    }

    public static string? GetColorGroup(string field)
    {
        if (field.Length == 0 || field[^1] is not ('R' or 'G' or 'B'))
            return null;

        var group = field[..^1];
        return FieldIndex.ContainsKey(group + "R") &&
               FieldIndex.ContainsKey(group + "G") &&
               FieldIndex.ContainsKey(group + "B")
            ? group
            : null;
    }

    public static string[] GetColorGroupFields(string group)
        => new[] { group + "R", group + "G", group + "B" };

    public static List<string> ForSkinColoration(IEnumerable<string> fields, HumanoidSkinColor coloration)
    {
        return fields.Where(field => coloration switch
        {
            HumanoidSkinColor.HumanToned => field != nameof(UniqueIdentifiersData.FurColorR)
                && field != nameof(UniqueIdentifiersData.FurColorG)
                && field != nameof(UniqueIdentifiersData.FurColorB),
            HumanoidSkinColor.Hues or HumanoidSkinColor.TintedHues or HumanoidSkinColor.VoxFeathers or HumanoidSkinColor.AnimalFur
                => field != nameof(UniqueIdentifiersData.SkinTone),
            _ => field != nameof(UniqueIdentifiersData.SkinTone)
                && field != nameof(UniqueIdentifiersData.FurColorR)
                && field != nameof(UniqueIdentifiersData.FurColorG)
                && field != nameof(UniqueIdentifiersData.FurColorB)
        }).ToList();
    }

    /// <summary>
    /// Fields the species can actually use, in tab order: hidden are the
    /// marking categories it has no budget for and the skin/fur colours its
    /// coloration never reads.
    /// </summary>
    public static List<string> SupportedFields(
        string speciesId,
        IPrototypeManager prototypes,
        IEnumerable<MarkingPrototypeInfo> markings)
    {
        var markingList = markings as IReadOnlyCollection<MarkingPrototypeInfo> ?? markings.ToList();
        var coloration = prototypes.Index<SpeciesPrototype>(speciesId).SkinColoration;
        return ForSkinColoration(
            Fields.Where(field => IsFieldAvailableForSpecies(field, speciesId, prototypes, markingList)),
            coloration);
    }

    public static string[]? Get(UniqueIdentifiersData data, string field)
        => FieldIndex.TryGetValue(field, out var entry) ? entry.Get(data) : null;

    /// <summary>Stores a copy so samples never share arrays with the DNA.</summary>
    public static void Set(UniqueIdentifiersData data, string field, string[] value)
    {
        if (FieldIndex.TryGetValue(field, out var entry))
            entry.Set(data, (string[]) value.Clone());
    }

    /// <summary>Clones every appearance array from one DNA into another.</summary>
    public static void CopyAll(UniqueIdentifiersData source, UniqueIdentifiersData target)
    {
        foreach (var entry in FieldTable)
            entry.Set(target, (string[]) entry.Get(source).Clone());
    }

    public static bool Copy(UniqueIdentifiersData source, UniqueIdentifiersData target, string field)
    {
        if (field == Name)
        {
            target.EntityName = source.EntityName;
            return true;
        }
        if (Get(source, field) is not { } value)
            return false;
        Set(target, field, value);
        return true;
    }
}
