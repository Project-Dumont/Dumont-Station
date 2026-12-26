using Content.Shared.Genetics.Systems;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared.Genetics;

[RegisterComponent, NetworkedComponent, Access(typeof(SharedDnaModifierSystem))]
public sealed partial class DnaModifierInjectorComponent : Component
{

    [ViewVariables(VVAccess.ReadOnly), DataField("uniqueIdentifiers")]
    public UniqueIdentifiersData? UniqueIdentifiers { get; set; } = default!;

    [ViewVariables(VVAccess.ReadOnly)]
    public string? UniqueIdentifierField { get; set; }

    [ViewVariables(VVAccess.ReadOnly)]
    public List<string>? UniqueIdentifierFields { get; set; }

    [ViewVariables(VVAccess.ReadOnly)]
    public List<EnzymesPrototypeInfo>? EnzymesPrototypes { get; set; } = default!;

    /// <summary>
    /// Whether this injector may activate the synthetic species gene. Only a
    /// complete saved sample with an active Species block or an injector
    /// explicitly filled with the Species block is allowed to change species,
    /// otherwise a sample taken from a humanoid would humanize every animal
    /// that has an upper form configured, merely because it carries a batch of
    /// ordinary genes.
    /// </summary>
    [ViewVariables(VVAccess.ReadOnly)]
    public bool TransferSpecies { get; set; }

    [DataField("injectSound")]
    public SoundSpecifier InjectSound = new SoundPathSpecifier("/Audio/Items/hypospray.ogg");
}

[RegisterComponent, Access(typeof(SharedDnaModifierSystem))]
public sealed partial class DnaModifierCleanRandomizeComponent : Component;

/// <summary>
/// Fills the injector with every current structural-enzyme gene enabled.
/// </summary>
[RegisterComponent, Access(typeof(SharedDnaModifierSystem))]
public sealed partial class DnaModifierActivateAllComponent : Component;
