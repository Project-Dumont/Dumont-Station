using System.Linq;
using Content.Server.Humanoid;
using Content.Shared.Genetics;
using Content.Shared.Genetics.Systems;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Prototypes;
using static Content.Shared.Genetics.Systems.SharedDnaModifierSystem;

namespace Content.Server.Genetics.System;

public sealed class EnsureMarkingSystem : EntitySystem
{
    [Dependency] private readonly HumanoidAppearanceSystem _humanoid = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;

    public static readonly ProtoId<MarkingPrototype> DefaultHorns = "LizardHornsDemonic";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EnsureHornsGenComponent, ComponentInit>(OnHornsInit);
        SubscribeLocalEvent<EnsureHornsGenComponent, ComponentShutdown>(OnHornsShutdown);
    }

    private void OnHornsInit(Entity<EnsureHornsGenComponent> ent, ref ComponentInit args)
    {
        if (TryComp<HumanoidAppearanceComponent>(ent, out _))
            _humanoid.AddMarking(ent, DefaultHorns, Color.Black);
    }

    private void OnHornsShutdown(Entity<EnsureHornsGenComponent> ent, ref ComponentShutdown args)
    {
        if (TryComp<HumanoidAppearanceComponent>(ent, out _))
            _humanoid.RemoveMarking(ent, DefaultHorns);
    }

    public void UpdateMarkingCategory(
        Entity<HumanoidAppearanceComponent> humanoid,
        MarkingSet markingSet,
        MarkingCategories category,
        string[] colorR, string[] colorG, string[] colorB,
        string[] style, string species,
        List<MarkingPrototypeInfo> markingPrototypes,
        string[]? secondaryColorR = null,
        string[]? secondaryColorG = null,
        string[]? secondaryColorB = null)
    {
        markingSet.RemoveCategory(category);
        if (style.All(c => c == "0"))
            return;

        if (category == MarkingCategories.HeadTop && HasComp<EnsureHornsGenComponent>(humanoid))
        {
            _humanoid.AddMarking(humanoid, DefaultHorns, Color.Black);
            return;
        }

        var bestMatch = FindBestMatchingMarking(style, species, markingPrototypes);
        if (bestMatch == null)
            return;

        var colors = new List<Color> { HexToColor(colorR, colorG, colorB) };

        if (category == MarkingCategories.Hair &&
            secondaryColorR != null &&
            secondaryColorG != null &&
            secondaryColorB != null)
        {
            colors.Add(HexToColor(secondaryColorR, secondaryColorG, secondaryColorB));
        }

        _humanoid.AddMarkingWithColors(humanoid, bestMatch.MarkingPrototypeId, colors);
    }

    /// <summary>
    /// Applies every stacked layer of a category captured in the DNA.
    /// Unlike <see cref="UpdateMarkingCategory"/> (which restores exactly one
    /// marking), this keeps multi-slot customizations — e.g. two kinds of
    /// horns in HeadTop — instead of wiping the category down to slot 1.
    /// </summary>
    public void UpdateMarkingCategoryLayers(
        Entity<HumanoidAppearanceComponent> humanoid,
        MarkingSet markingSet,
        MarkingCategories category,
        IReadOnlyList<(string[] Style, string[] ColorR, string[] ColorG, string[] ColorB)> layers,
        string species,
        List<MarkingPrototypeInfo> markingPrototypes)
    {
        markingSet.RemoveCategory(category);

        if (category == MarkingCategories.HeadTop && HasComp<EnsureHornsGenComponent>(humanoid))
        {
            _humanoid.AddMarking(humanoid, DefaultHorns, Color.Black);
            return;
        }

        // The species' marking points are the same budget the character editor
        // uses, so a tail that only accepts one marking cannot receive a second
        // layer just because the DNA stored one.
        var layerLimit = MarkingLayerLimit(species, category);
        if (layerLimit <= 0)
            return;

        var applied = 0;
        foreach (var layer in layers)
        {
            if (applied >= layerLimit)
                break;

            // A layer absent from the DNA (empty style) simply does not exist
            // on the body; all-zero styles mean "no marking", matching the
            // single-slot behavior.
            if (layer.Style.Length < 3 || layer.Style.All(c => c == "0"))
                continue;
            if (layer.ColorR.Length < 3 || layer.ColorG.Length < 3 || layer.ColorB.Length < 3)
                continue;

            var bestMatch = FindBestMatchingMarking(layer.Style, species, markingPrototypes);
            if (bestMatch == null)
                continue;

            try
            {
                _humanoid.AddMarkingWithColors(humanoid, bestMatch.MarkingPrototypeId,
                    new List<Color> { HexToColor(layer.ColorR, layer.ColorG, layer.ColorB) });
                applied++;
            }
            catch (FormatException)
            {
                // Malformed legacy value: skip this layer instead of throwing.
                continue;
            }
        }
    }

    /// <summary>
    /// Stacked layers allowed for a category on this species. Categories the
    /// species does not list in its marking points have no limit in the
    /// character editor, so they fall back to the DNA cap.
    /// </summary>
    private int MarkingLayerLimit(string species, MarkingCategories category)
    {
        if (!_prototype.TryIndex<SpeciesPrototype>(species, out var speciesProto) ||
            !_prototype.TryIndex(speciesProto.MarkingPoints, out var pointsProto) ||
            !pointsProto.Points.TryGetValue(category, out var points))
            return AppearanceGene.MaxMarkingLayers;

        return Math.Clamp(points.Points, 0, AppearanceGene.MaxMarkingLayers);
    }

    private MarkingPrototypeInfo? FindBestMatchingMarking(string[] style, string species, List<MarkingPrototypeInfo> markingPrototypes)
    {
        MarkingPrototypeInfo? bestMatch = null;
        int bestScore = int.MaxValue;

        foreach (var marking in markingPrototypes)
        {
            if (!string.IsNullOrEmpty(marking.Species) && !marking.Species.Contains(species))
                continue;

            int score = CalculateStyleMatchScore(marking.HexValue, style);
            if (score < bestScore)
            {
                bestScore = score;
                bestMatch = marking;
            }
        }

        return bestMatch;
    }

    private int CalculateStyleMatchScore(string[] markingStyle, string[] targetStyle)
    {
        int score = 0;
        for (int i = 0; i < markingStyle.Length; i++)
        {
            if (i >= targetStyle.Length)
                break;

            int markingValue = Convert.ToInt32(markingStyle[i], 16);
            int targetValue = Convert.ToInt32(targetStyle[i], 16);
            score += Math.Abs(markingValue - targetValue);
        }

        return score;
    }
}
