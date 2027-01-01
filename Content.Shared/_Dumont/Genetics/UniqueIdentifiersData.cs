using Content.Shared.Genetics.Systems;
using Robust.Shared.Serialization;

namespace Content.Shared.Genetics;

[Serializable, NetSerializable]
[Access(typeof(SharedDnaModifierSystem), typeof(EnzymeInfo), typeof(AppearanceGene), Other = AccessPermissions.ReadWriteExecute)]
public sealed class UniqueIdentifiersData
{
    public string? EntityName { get; set; }
    public string ID { get; set; } = string.Empty;
    public string[] HairColorR { get; set; } = Array.Empty<string>();
    public string[] HairColorG { get; set; } = Array.Empty<string>();
    public string[] HairColorB { get; set; } = Array.Empty<string>();
    public string[] SecondaryHairColorR { get; set; } = Array.Empty<string>();
    public string[] SecondaryHairColorG { get; set; } = Array.Empty<string>();
    public string[] SecondaryHairColorB { get; set; } = Array.Empty<string>();
    public string[] BeardColorR { get; set; } = Array.Empty<string>();
    public string[] BeardColorG { get; set; } = Array.Empty<string>();
    public string[] BeardColorB { get; set; } = Array.Empty<string>();
    public string[] SkinTone { get; set; } = new[] { "0", "0", "0" };
    public string[] FurColorR { get; set; } = new[] { "0", "0", "0" };
    public string[] FurColorG { get; set; } = new[] { "0", "0", "0" };
    public string[] FurColorB { get; set; } = new[] { "0", "0", "0" };
    public string[] HeadAccessoryColorR { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColorG { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColorB { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColorR { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColorG { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColorB { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColorR { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColorG { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColorB { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColorR { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColorG { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColorB { get; set; } = Array.Empty<string>();
    // Snout (muzzle) marking color and style; used by species such as
    // Reptilian whose snout is a discrete marking.
    public string[] SnoutColorR { get; set; } = Array.Empty<string>();
    public string[] SnoutColorG { get; set; } = Array.Empty<string>();
    public string[] SnoutColorB { get; set; } = Array.Empty<string>();
    // Extra slots for categories that allow stacking several markings in the
    // character customization menu (e.g. two horns in HeadTop). Empty arrays
    // mean the layer does not exist on the body.
    public string[] HeadAccessoryColor2R { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor2G { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor2B { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor3R { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor3G { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor3B { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor2R { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor2G { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor2B { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor3R { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor3G { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor3B { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor2R { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor2G { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor2B { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor3R { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor3G { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor3B { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor2R { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor2G { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor2B { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor3R { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor3G { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor3B { get; set; } = Array.Empty<string>();
    public string[] SnoutColor2R { get; set; } = Array.Empty<string>();
    public string[] SnoutColor2G { get; set; } = Array.Empty<string>();
    public string[] SnoutColor2B { get; set; } = Array.Empty<string>();
    public string[] SnoutColor3R { get; set; } = Array.Empty<string>();
    public string[] SnoutColor3G { get; set; } = Array.Empty<string>();
    public string[] SnoutColor3B { get; set; } = Array.Empty<string>();
    public string[] EyeColorR { get; set; } = Array.Empty<string>();
    public string[] EyeColorG { get; set; } = Array.Empty<string>();
    public string[] EyeColorB { get; set; } = Array.Empty<string>();
    public string[] Gender { get; set; } = Array.Empty<string>();
    public string[] HairStyle { get; set; } = Array.Empty<string>();
    public string[] BeardStyle { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryStyle { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingStyle { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingStyle { get; set; } = Array.Empty<string>();
    public string[] TailMarkingStyle { get; set; } = Array.Empty<string>();
    public string[] SnoutStyle { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryStyle2 { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryStyle3 { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingStyle2 { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingStyle3 { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingStyle2 { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingStyle3 { get; set; } = Array.Empty<string>();
    public string[] TailMarkingStyle2 { get; set; } = Array.Empty<string>();
    public string[] TailMarkingStyle3 { get; set; } = Array.Empty<string>();
    public string[] SnoutStyle2 { get; set; } = Array.Empty<string>();
    public string[] SnoutStyle3 { get; set; } = Array.Empty<string>();
    // Slots 4-6 give the layered categories the same headroom the character
    // editor offers (chest markings and head accessories allow several layers).
    public string[] HeadAccessoryColor4R { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor4G { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor4B { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor5R { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor5G { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor5B { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor6R { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor6G { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryColor6B { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryStyle4 { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryStyle5 { get; set; } = Array.Empty<string>();
    public string[] HeadAccessoryStyle6 { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor4R { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor4G { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor4B { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor5R { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor5G { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor5B { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor6R { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor6G { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingColor6B { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingStyle4 { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingStyle5 { get; set; } = Array.Empty<string>();
    public string[] HeadMarkingStyle6 { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor4R { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor4G { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor4B { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor5R { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor5G { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor5B { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor6R { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor6G { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingColor6B { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingStyle4 { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingStyle5 { get; set; } = Array.Empty<string>();
    public string[] BodyMarkingStyle6 { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor4R { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor4G { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor4B { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor5R { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor5G { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor5B { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor6R { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor6G { get; set; } = Array.Empty<string>();
    public string[] TailMarkingColor6B { get; set; } = Array.Empty<string>();
    public string[] TailMarkingStyle4 { get; set; } = Array.Empty<string>();
    public string[] TailMarkingStyle5 { get; set; } = Array.Empty<string>();
    public string[] TailMarkingStyle6 { get; set; } = Array.Empty<string>();
    public string[] SnoutColor4R { get; set; } = Array.Empty<string>();
    public string[] SnoutColor4G { get; set; } = Array.Empty<string>();
    public string[] SnoutColor4B { get; set; } = Array.Empty<string>();
    public string[] SnoutColor5R { get; set; } = Array.Empty<string>();
    public string[] SnoutColor5G { get; set; } = Array.Empty<string>();
    public string[] SnoutColor5B { get; set; } = Array.Empty<string>();
    public string[] SnoutColor6R { get; set; } = Array.Empty<string>();
    public string[] SnoutColor6G { get; set; } = Array.Empty<string>();
    public string[] SnoutColor6B { get; set; } = Array.Empty<string>();
    public string[] SnoutStyle4 { get; set; } = Array.Empty<string>();
    public string[] SnoutStyle5 { get; set; } = Array.Empty<string>();
    public string[] SnoutStyle6 { get; set; } = Array.Empty<string>();
    // Stored as three decimal digits representing percentage scale (100 = normal).
    public string[] Height { get; set; } = new[] { "1", "0", "0" };
    public string[] Width { get; set; } = new[] { "1", "0", "0" };

    /// <summary>
    /// Deep copy. Every DNA sample owns its arrays, so samples saved in a
    /// disk or buffer can never mutate the live body's data.
    /// </summary>
    public UniqueIdentifiersData Clone()
    {
        var copy = (UniqueIdentifiersData) MemberwiseClone();
        AppearanceGene.CopyAll(this, copy);
        return copy;
    }
}
