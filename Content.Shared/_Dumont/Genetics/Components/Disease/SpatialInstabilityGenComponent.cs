// SPDX-FileCopyrightText: 2026 Dumont Station Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Physics;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Shared.Genetics;

/// <summary>
/// Periodically teleports the carrier to a random nearby position, leaving a
/// bluespace pulse at both the departure and arrival points.
/// </summary>
[RegisterComponent]
public sealed partial class SpatialInstabilityGenComponent : Component
{
    /// <summary>
    /// Minimum interval between jumps, in seconds.
    /// </summary>
    [DataField]
    public float JumpMinInterval = 15f;

    /// <summary>
    /// Maximum interval between jumps, in seconds.
    /// </summary>
    [DataField]
    public float JumpMaxInterval = 25f;

    /// <summary>
    /// Minimum jump distance.
    /// </summary>
    [DataField]
    public float RangeMin = 10f;

    /// <summary>
    /// Maximum jump distance.
    /// </summary>
    [DataField]
    public float RangeMax = 15f;

    /// <summary>
    /// Collision mask used to stop the jump before a wall.
    /// </summary>
    [DataField]
    public int CollisionMask = (int) CollisionGroup.Impassable;

    /// <summary>
    /// Visual spawned at the departure and arrival points.
    /// </summary>
    [DataField]
    public EntProtoId Effect = "DumontSpatialInstabilityEffect";

    /// <summary>
    /// Secondary bluespace burst spawned along with <see cref="Effect"/>.
    /// </summary>
    [DataField]
    public EntProtoId BurstEffect = "DumontSpatialInstabilityBurst";

    /// <summary>
    /// Sound played where the carrier disappears.
    /// </summary>
    [DataField]
    public SoundSpecifier DepartureSound = new SoundPathSpecifier("/Audio/Effects/teleport_departure.ogg");

    /// <summary>
    /// Sound played where the carrier reappears.
    /// </summary>
    [DataField]
    public SoundSpecifier ArrivalSound = new SoundPathSpecifier("/Audio/Effects/teleport_arrival.ogg");

    /// <summary>
    /// Server-side timer for the next jump.
    /// </summary>
    public TimeSpan NextJumpTime;
}
