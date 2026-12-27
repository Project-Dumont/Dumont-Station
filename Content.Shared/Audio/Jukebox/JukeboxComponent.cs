// SPDX-FileCopyrightText: 2024 iNVERTED <alextjorgensen@gmail.com>
// SPDX-FileCopyrightText: 2024 metalgearsloth <31366439+metalgearsloth@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 Aiden <28298836+Aidenkrz@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 GabyChangelog <agentepanela2@gmail.com>
// SPDX-FileCopyrightText: 2025 mkanke-real <mikekanke@gmail.com>
//
// SPDX-License-Identifier: MIT

using Content.Shared._Gabystation.Jukebox;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Timing;

namespace Content.Shared.Audio.Jukebox;

[NetworkedComponent, RegisterComponent, AutoGenerateComponentState(true)]
[Access(typeof(SharedJukeboxSystem), typeof(SharedJukeboxMusicSystem))]
public sealed partial class JukeboxComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<JukeboxPrototype>? SelectedSongId;

    [DataField, AutoNetworkedField]
    public EntityUid? AudioStream;

    /// <summary>
    /// RSI state for the jukebox being on.
    /// </summary>
    [DataField]
    public string? OnState;

    /// <summary>
    /// RSI state for the jukebox being on.
    /// </summary>
    [DataField]
    public string? OffState;

    /// <summary>
    /// RSI state for the jukebox track being selected.
    /// </summary>
    [DataField]
    public string? SelectState;

    [DataField]
    public bool NeedsBattery = false;

    // Dumont 
    /// <summary>
    /// Locked by someone using the Jukefy cartridge(the jukebox menu can't be opened and only Jukefy can change songs)
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Locked;
    
    /// Gabystation
    /// <summary>
    /// How far away this jukebox can potentially be heard.
    /// </summary>
    [DataField]
    public float Range = 10f;

    [ViewVariables]
    public bool Selecting;

    [ViewVariables]
    public float SelectAccumulator;

    // Estação Pirata volume slider
    [ViewVariables, AutoNetworkedField]
    public float Volume = 50f;

    public float MinVolume = -30f;
    public float MaxVolume = 0f;
    public float MinSlider = 0f;
    public float MaxSlider = 100f;
    // /Estação Pirata


    // Note: Both of these are technically mutually exclusive, since Loop just loops one song instead of the playlist.
    // However, i chose to do it this way in case playlist loop is needed/wanted.
    /// <summary>
    /// Whether to shuffle, AKA, play a random song as soon as the current one finishes.
    /// </summary>
    [ViewVariables, AutoNetworkedField]
    public bool DoShuffle = false;


    /// <summary>
    /// Whether to loop the current song.
    /// </summary>
    [ViewVariables, AutoNetworkedField]
    public bool DoLoop = false;

}

[Serializable, NetSerializable]
public sealed class JukeboxPlayingMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class JukeboxPauseMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class JukeboxStopMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class JukeboxSelectedMessage(ProtoId<JukeboxPrototype> songId) : BoundUserInterfaceMessage
{
    public ProtoId<JukeboxPrototype> SongId { get; } = songId;
}

[Serializable, NetSerializable]
public sealed class JukeboxSetTimeMessage(float songTime) : BoundUserInterfaceMessage
{
    public float SongTime { get; } = songTime;
}

// <Estação Pirata volume slider>
[Serializable, NetSerializable]
public sealed class JukeboxSetVolumeMessage(float volume) : BoundUserInterfaceMessage
{
    public float Volume { get; } = volume;
}
// </Estação Pirata>

[Serializable, NetSerializable]
public sealed class JukeboxToggleLoopMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public sealed class JukeboxToggleShuffleMessage : BoundUserInterfaceMessage;


public sealed class JukeboxSongFinishedEvent : HandledEntityEventArgs;

[Serializable, NetSerializable]
public enum JukeboxVisuals : byte
{
    VisualState
}

[Serializable, NetSerializable]
public enum JukeboxVisualState : byte
{
    On,
    Off,
    Select,
}

public enum JukeboxVisualLayers : byte
{
    Base
}
