using Content.Shared.Audio.Jukebox;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Dumont.CartridgeLoader.Cartridges;

/// <summary>
/// Connection between the jukebox remote cartridge and its linked jukebox.
/// </summary>
[Serializable, NetSerializable]
public enum JukeboxRemoteStatus : byte
{
    Unlinked,
    Connected,
    OutOfRange,
    NoPower,
}

[Serializable, NetSerializable]
public sealed class JukeboxRemoteUiState : BoundUserInterfaceState
{
    public readonly JukeboxRemoteStatus Status;
    public readonly ProtoId<JukeboxPrototype>? SongId;
    public readonly bool Playing;
    public readonly float Volume;

    public readonly float Position;

    public readonly float Length;

    public readonly bool Locked;

    public readonly bool Seekable;

    public JukeboxRemoteUiState(
        JukeboxRemoteStatus status,
        ProtoId<JukeboxPrototype>? songId,
        bool playing,
        float volume,
        float position = 0f,
        float length = 0f,
        bool locked = false,
        bool seekable = false)
    {
        Status = status;
        SongId = songId;
        Playing = playing;
        Volume = volume;
        Position = position;
        Length = length;
        Locked = locked;
        Seekable = seekable;
    }

    /// <summary>
    /// Used to avoid sending identical states every tick.
    /// </summary>
    public bool SameAs(JukeboxRemoteUiState other)
    {
        return Status == other.Status
               && SongId == other.SongId
               && Playing == other.Playing
               && MathF.Abs(Volume - other.Volume) < 0.01f
               // The time is shown in whole seconds, only a new second needs a new state.
               && (int) Position == (int) other.Position
               && MathF.Abs(Length - other.Length) < 0.01f
               && Locked == other.Locked
               && Seekable == other.Seekable;
    }
}
