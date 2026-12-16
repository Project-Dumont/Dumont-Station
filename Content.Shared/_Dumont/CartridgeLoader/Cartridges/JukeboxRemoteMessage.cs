using Content.Shared.CartridgeLoader;
using Robust.Shared.Serialization;

namespace Content.Shared._Dumont.CartridgeLoader.Cartridges;

[Serializable, NetSerializable]
public enum JukeboxRemoteAction : byte
{
    Play,
    Pause,
    Stop,
    SelectSong,
    SetVolume,
    Unlink,
    Seek,
    ToggleLock,
}

/// <summary>
/// Sent by the jukebox remote UI to the server, the server validates 
/// link, range, power, song id, volume before changing in the jukebox.
/// </summary>
[Serializable, NetSerializable]
public sealed class JukeboxRemoteMessage : CartridgeMessageEvent
{
    public readonly JukeboxRemoteAction Action;

    /// <summary>Only used by <see cref="JukeboxRemoteAction.SelectSong"/>.</summary>
    public readonly string? SongId;

    /// <summary>Only used by <see cref="JukeboxRemoteAction.SetVolume"/>. Slider value, 0-100.</summary>
    public readonly float Volume;

    /// <summary>Only used by <see cref="JukeboxRemoteAction.Seek"/>. Position to jump to, in seconds.</summary>
    public readonly float Time;

    public JukeboxRemoteMessage(JukeboxRemoteAction action, string? songId = null, float volume = 0f, float time = 0f)
    {
        Action = action;
        SongId = songId;
        Volume = volume;
        Time = time;
    }
}
