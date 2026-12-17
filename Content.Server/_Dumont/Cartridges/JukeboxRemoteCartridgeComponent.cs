using Content.Shared._Dumont.CartridgeLoader.Cartridges;
using Robust.Shared.Audio;

namespace Content.Server._Dumont.CartridgeLoader.Cartridges;

/// <summary>
/// Remotely controls the jukebox it was linked to by using the PDA on it.
/// </summary>
[RegisterComponent]
public sealed partial class JukeboxRemoteCartridgeComponent : Component
{
    [DataField]
    public float Range = 20f;

    [ViewVariables]
    public EntityUid? LinkedJukebox;

    [DataField]
    public SoundSpecifier LinkSound = new SoundPathSpecifier("/Audio/Machines/scan_finish.ogg", AudioParams.Default.WithVariation(0.25f));

    /// <summary>
    /// Last state sent to the client, used to only push updates when something changed.
    /// </summary>
    public JukeboxRemoteUiState? LastState;

    /// <summary>
    /// Song whose length is cached in <see cref="CachedLength"/>, so the audio file isn't measured every update.
    /// </summary>
    public string? CachedSong;

    public float CachedLength;
}
