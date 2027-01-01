// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.GameStates;

namespace Content.Shared.Genetics;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DnaModifierConsoleComponent : Component
{
    public const string ScannerPort = "MedicalScannerSender";

    [ViewVariables]
    public EntityUid? GeneticScanner = null;

    [DataField("maxDistance")]
    public float MaxDistance = 4f;

    public bool GeneticScannerInRange = true;

    public TimeSpan NextUpdate;
    public TimeSpan UpdateInterval = TimeSpan.FromSeconds(2);

    [DataField, AutoNetworkedField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan LastInjectorTime;

    [DataField, AutoNetworkedField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan LastSubjectInjectTime;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan InjectorCooldown = TimeSpan.FromSeconds(30);

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan SubjectInjectCooldown = TimeSpan.FromSeconds(30);

    [ViewVariables]
    public TimeSpan LastGeneToggleTime;

    [DataField("clickSound"), ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier ClickSound = new SoundPathSpecifier("/Audio/Machines/machine_switch.ogg");

    // How long the Combine tab takes to resolve a combination. Progress is
    // shown in the tab while the reaction runs.
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan CombineDuration = TimeSpan.FromSeconds(10);

    [DataField("combineSuccessSound"), ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier CombineSuccessSound = new SoundPathSpecifier("/Audio/Machines/high_tech_confirm.ogg");

    [DataField("combineFailureSound"), ViewVariables(VVAccess.ReadWrite)]
    public SoundSpecifier CombineFailureSound = new SoundPathSpecifier("/Audio/Machines/airlock_deny.ogg");
}
