using System;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Preferences;
using Robust.Shared.Prototypes;

namespace Content.Shared._CD.Records;

public static class CharacterRecordSizeHelper
{
    public static bool TryCalculateMetrics(
        HumanoidCharacterProfile? profile,
        IPrototypeManager prototypes,
        out int heightCentimeters,
        out int weightKilograms)
    {
        heightCentimeters = 0;
        weightKilograms = 0;

        if (profile == null || !prototypes.TryIndex<SpeciesPrototype>(profile.Species, out var species))
            return false;

        var heightScale = profile.Height > 0f ? profile.Height : 1f;
        var widthScale = profile.Width > 0f ? profile.Width : 1f;
        var height = species.AverageHeight * (heightScale - 1f) * 2f + species.AverageHeight;
        var weight = species.StandardWeight +
                     species.StandardDensity * (widthScale * heightScale * heightScale - 1f);

        heightCentimeters = Math.Clamp((int) Math.Round(height), 0, PlayerProvidedCharacterRecords.MaxHeight);
        weightKilograms = Math.Clamp((int) Math.Round(weight), 0, PlayerProvidedCharacterRecords.MaxWeight);
        return true;
    }
}
