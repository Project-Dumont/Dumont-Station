using Robust.Shared.Serialization;

namespace Content.Shared._LP.Mobs.Events;

/// <summary>
/// Sent by the client to update sounds.
/// </summary>
[Serializable, NetSerializable]
public sealed class CritStateAudioEvent : EntityEventArgs;
