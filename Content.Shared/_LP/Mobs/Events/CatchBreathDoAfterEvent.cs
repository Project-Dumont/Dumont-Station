using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared._LP.Mobs.Events;

/// <summary>
/// Raised when the action finishes.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class CatchBreathDoAfterEvent : SimpleDoAfterEvent;
