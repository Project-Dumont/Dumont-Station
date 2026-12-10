// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Nuke;
using Robust.Shared.Audio;

namespace Content.Server._Dumont.Nuke;

/// <summary>
/// S.A.A.E. announcements for rearming and disarming a nuke.
/// </summary>
[RegisterComponent, Access(typeof(NukeSystem))]
public sealed partial class NukeSaaeComponent : Component
{
    /// <summary>
    /// Replaces the alert level sound when the nuke gets armed again.
    /// </summary>
    [DataField]
    public SoundSpecifier RearmSound = new SoundPathSpecifier("/Audio/_Dumont/Announcements/nuke_reactivated_saae.ogg");

    /// <summary>
    /// Replaces the alert level sound when the nuke gets disarmed.
    /// </summary>
    [DataField]
    public SoundSpecifier DisarmSound = new SoundPathSpecifier("/Audio/_Dumont/Announcements/nuke_cancelled_saae.ogg");

    [ViewVariables]
    public bool ArmedBefore;
}
