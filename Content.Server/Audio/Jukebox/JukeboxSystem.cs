// SPDX-FileCopyrightText: 2024 12rabbits <53499656+12rabbits@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Alzore <140123969+Blackern5000@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 ArtisticRoomba <145879011+ArtisticRoomba@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Brandon Hu <103440971+Brandon-Huu@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Dimastra <65184747+Dimastra@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Dimastra <dimastra@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Ed <96445749+TheShuEd@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Emisse <99158783+Emisse@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Eoin Mcloughlin <helloworld@eoinrul.es>
// SPDX-FileCopyrightText: 2024 IProduceWidgets <107586145+IProduceWidgets@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 JIPDawg <51352440+JIPDawg@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 JIPDawg <JIPDawg93@gmail.com>
// SPDX-FileCopyrightText: 2024 Mervill <mervills.email@gmail.com>
// SPDX-FileCopyrightText: 2024 Moomoobeef <62638182+Moomoobeef@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Nemanja <98561806+EmoGarbage404@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 PJBot <pieterjan.briers+bot@gmail.com>
// SPDX-FileCopyrightText: 2024 Pieter-Jan Briers <pieterjan.briers+git@gmail.com>
// SPDX-FileCopyrightText: 2024 Pieter-Jan Briers <pieterjan.briers@gmail.com>
// SPDX-FileCopyrightText: 2024 Piras314 <p1r4s@proton.me>
// SPDX-FileCopyrightText: 2024 PopGamer46 <yt1popgamer@gmail.com>
// SPDX-FileCopyrightText: 2024 PursuitInAshes <pursuitinashes@gmail.com>
// SPDX-FileCopyrightText: 2024 QueerNB <176353696+QueerNB@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Saphire Lattice <lattice@saphi.re>
// SPDX-FileCopyrightText: 2024 ShadowCommander <10494922+ShadowCommander@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Simon <63975668+Simyon264@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Spessmann <156740760+Spessmann@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Tadeo <td12233a@gmail.com>
// SPDX-FileCopyrightText: 2024 Thomas <87614336+Aeshus@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 Winkarst <74284083+Winkarst-cpu@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 deltanedas <39013340+deltanedas@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 deltanedas <@deltanedas:kde.org>
// SPDX-FileCopyrightText: 2024 eoineoineoin <github@eoinrul.es>
// SPDX-FileCopyrightText: 2024 github-actions[bot] <41898282+github-actions[bot]@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 iNVERTED <alextjorgensen@gmail.com>
// SPDX-FileCopyrightText: 2024 lzk <124214523+lzk228@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 metalgearsloth <31366439+metalgearsloth@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 slarticodefast <161409025+slarticodefast@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 stellar-novas <stellar_novas@riseup.net>
// SPDX-FileCopyrightText: 2024 themias <89101928+themias@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 Aiden <28298836+Aidenkrz@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 Fildrance <fildrance@gmail.com>
// SPDX-FileCopyrightText: 2025 GabyChangelog <agentepanela2@gmail.com>
// SPDX-FileCopyrightText: 2025 SX-7 <sn1.test.preria.2002@gmail.com>
// SPDX-FileCopyrightText: 2025 mkanke-real <mikekanke@gmail.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel;
using System.Linq;
using System.Net.Security;
using System.Reflection.Metadata;
using System.Collections.Generic;
using Content.Server._Gabystation.Jukebox;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.PowerCell;
using Content.Shared.Audio.Jukebox;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Power;
using Microsoft.VisualBasic.FileIO;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Spawners;
using Robust.Shared.Audio.Systems;
using JukeboxComponent = Content.Shared.Audio.Jukebox.JukeboxComponent;

namespace Content.Server.Audio.Jukebox;


public sealed partial class JukeboxSystem : SharedJukeboxSystem
{
    [Dependency] private readonly IPrototypeManager _protoManager = default!;
    [Dependency] private readonly AppearanceSystem _appearanceSystem = default!;
    [Dependency] private readonly PowerCellSystem _powerCell = default!;
    [Dependency] private readonly ItemToggleSystem _toggle = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!; // Dumont Jukefy
    [Dependency] private IPrototypeManager _protoManager = default!;
    [Dependency] private AppearanceSystem _appearanceSystem = default!;
    [Dependency] private PowerCellSystem _powerCell = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;

    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<JukeboxComponent, JukeboxSelectedMessage>(OnJukeboxSelected);
        SubscribeLocalEvent<JukeboxComponent, JukeboxPlayingMessage>(OnJukeboxPlay);
        SubscribeLocalEvent<JukeboxComponent, JukeboxPauseMessage>(OnJukeboxPause);
        SubscribeLocalEvent<JukeboxComponent, JukeboxStopMessage>(OnJukeboxStop);
        SubscribeLocalEvent<JukeboxComponent, JukeboxSetTimeMessage>(OnJukeboxSetTime);
        SubscribeLocalEvent<JukeboxComponent, JukeboxSetVolumeMessage>(OnJukeboxSetVolume); // Estação Pirata volume slider
        SubscribeLocalEvent<JukeboxComponent, ComponentInit>(OnComponentInit);
        SubscribeLocalEvent<JukeboxComponent, ComponentShutdown>(OnComponentShutdown);
        SubscribeLocalEvent<JukeboxComponent, PowerChangedEvent>(OnPowerChanged);
        SubscribeLocalEvent<JukeboxComponent, ItemToggledEvent>(OnToggled);

        SubscribeLocalEvent<JukeboxComponent, JukeboxToggleLoopMessage>(OnJukeboxToggleLoop);
        SubscribeLocalEvent<JukeboxComponent, JukeboxToggleShuffleMessage>(OnJukeboxToggleShuffle);
        SubscribeLocalEvent<JukeboxComponent, JukeboxSongFinishedEvent>(OnSongFinished);
    }

    private void OnJukeboxToggleLoop(Entity<JukeboxComponent> ent, ref JukeboxToggleLoopMessage msg)
    {
        ent.Comp.DoLoop = !ent.Comp.DoLoop;
        ent.Comp.DoShuffle = ent.Comp.DoLoop ? false : ent.Comp.DoLoop;

        Dirty(ent);
    }

    private void OnSongFinished(EntityUid uid, JukeboxComponent component, JukeboxSongFinishedEvent ev)
    {
        if (DoLoop(uid, component))
            return;

        if (DoShuffle(uid, component))
            return;
    }
    private bool DoShuffle(EntityUid ent, JukeboxComponent comp)
    {
        if (!comp.DoShuffle)
            return false;

        if (comp.DoLoop)
            return false;

        comp.SelectedSongId = SelectRandomSong();
        Restart(ent, comp);
        return true;
    }

    private bool DoLoop(EntityUid uid, JukeboxComponent comp)
    {
        if (!comp.DoLoop)
            return false;

        if (comp.DoShuffle)
            return false;

        Restart(uid, comp);
        return true;
    }

    public void Restart(EntityUid uid, JukeboxComponent comp)
    {
        comp.AudioStream = Audio.Stop(comp.AudioStream);
        JukeboxPlay(uid, comp);
    }

    private void OnJukeboxToggleShuffle(Entity<JukeboxComponent> ent, ref JukeboxToggleShuffleMessage msg)
    {
        ent.Comp.DoShuffle = !ent.Comp.DoShuffle;
        ent.Comp.DoLoop = ent.Comp.DoShuffle ? false : ent.Comp.DoLoop;

        Dirty(ent);
    }
    private ProtoId<JukeboxPrototype> SelectRandomSong()
    {
        var protos = _protoManager.EnumeratePrototypes<JukeboxPrototype>();
        return _random.Pick(protos.ToList());
    }

    private void OnComponentInit(EntityUid uid, JukeboxComponent component, ComponentInit args)
    {
        if (HasComp<ApcPowerReceiverComponent>(uid))
        {
            TryUpdateVisualState(uid, component);
        }
    }

    private void OnJukeboxPlay(EntityUid uid, JukeboxComponent component, ref JukeboxPlayingMessage args)
    {
        if (component.Locked) // Dumont Jukefy
            return;

        Play(uid, component);
    }

    // Dumont Jukefy
    // Public so the Jukefy cartridge can reuse the jukebox's own code paths.

    /// <summary>
    /// Whether the jukebox currently has an audio stream playing.
    /// </summary>
    public bool IsPlaying(JukeboxComponent component)
    {
        return Audio.IsPlaying(component.AudioStream);
    }

    /// <summary>
    /// Jumps to a point of the current song, in seconds. Does nothing if nothing is playing or paused.
    /// </summary>
    public void SetTime(JukeboxComponent component, float seconds)
    {
        if (component.AudioStream == null)
            return;

        Audio.SetPlaybackPosition(component.AudioStream, seconds);
    }

    /// <summary>
    /// Locks or unlocks the jukebox. While locked, its own menu can't be opened and its menu messages are ignored,
    /// so the songs can only be changed through the cartridge.
    /// </summary>
    public void SetLocked(EntityUid uid, JukeboxComponent component, bool locked)
    {
        if (component.Locked == locked)
            return;

        component.Locked = locked;
        Dirty(uid, component);

        // Whoever has the menu open when it gets locked is kicked out of it.
        if (locked)
            _ui.CloseUi(uid, JukeboxUiKey.Key);
    }
    // Dumont Jukefy

    public void Play(EntityUid uid, JukeboxComponent component)
    {
        if (!CanPlay(uid, component))
            return;

        JukeboxPlay(uid, component);
    }

    private void JukeboxPlay(EntityUid uid, JukeboxComponent component)
    {
        if (Exists(component.AudioStream))
        {
            Audio.SetState(component.AudioStream, AudioState.Playing);
        }
        else
        {
            component.AudioStream = Audio.Stop(component.AudioStream);

            if (string.IsNullOrEmpty(component.SelectedSongId) ||
                !_protoManager.TryIndex(component.SelectedSongId, out var jukeboxProto))
            {
                return;
            }

            // Gabystation - begin jukebox fix
            var music = Audio.PlayPvs(jukeboxProto.Path, uid, AudioParams.Default.WithMaxDistance(component.Range).WithVolume(MapToRange(component.Volume, component.MinSlider, component.MaxSlider, component.MinVolume, component.MaxVolume)))?.Entity; // Estação Pirata

            

            component.AudioStream = music;
            if (music is not null)
                EnsureComp<JukeboxMusicComponent>(music.Value).Jukebox = uid;
            // Gabystation - end jukebox fix


            Dirty(uid, component);
        }
    }

    private void OnJukeboxPause(Entity<JukeboxComponent> ent, ref JukeboxPauseMessage args)
    {
        if (ent.Comp.Locked) // Dumont Jukefy
            return;

        Pause(ent);
    }

    public void Pause(Entity<JukeboxComponent> ent)
    {
        Audio.SetState(ent.Comp.AudioStream, AudioState.Paused);
    }

    private void OnJukeboxSetTime(EntityUid uid, JukeboxComponent component, JukeboxSetTimeMessage args)
    {
        if (component.Locked) // Dumont Jukefy
            return;

        if (TryComp(args.Actor, out ActorComponent? actorComp))
        {
            var offset = actorComp.PlayerSession.Channel.Ping * 1.5f / 1000f;
            Audio.SetPlaybackPosition(component.AudioStream, args.SongTime + offset);
        }
    }

    // <Estação Pirata volume slider>
    private void OnJukeboxSetVolume(EntityUid uid, JukeboxComponent component, JukeboxSetVolumeMessage args)
    {
        if (component.Locked) // Dumont Jukefy
            return;

        SetVolume(uid, component, args.Volume);
    }

    public void SetVolume(EntityUid uid, JukeboxComponent component, float volume)
    {
        if (!float.IsFinite(volume))
            return;

        volume = Math.Clamp(volume, component.MinSlider, component.MaxSlider);

        SetJukeboxVolume(uid, component, volume);

        if (!TryComp<AudioComponent>(component.AudioStream, out var audioComponent))
            return;

        Audio.SetVolume(component.AudioStream, MapToRange(volume, component.MinSlider, component.MaxSlider, component.MinVolume, component.MaxVolume));
    }
    // </Estação Pirata volume slider>

    private void OnPowerChanged(Entity<JukeboxComponent> entity, ref PowerChangedEvent args)
    {
        TryUpdateVisualState(entity);

        if (!this.IsPowered(entity.Owner, EntityManager))
        {
            Stop(entity);
        }
    }

    private void OnJukeboxStop(Entity<JukeboxComponent> entity, ref JukeboxStopMessage args)
    {
        if (entity.Comp.Locked) // Dumont Jukefy
            return;

        Stop(entity);
    }

    public void Stop(Entity<JukeboxComponent> entity)
    {
        Audio.SetState(entity.Comp.AudioStream, AudioState.Stopped);

        Dirty(entity);
    }

    private void OnJukeboxSelected(EntityUid uid, JukeboxComponent component, JukeboxSelectedMessage args)
    {
        if (component.Locked) // Dumont Jukefy
            return;

        SelectSong(uid, component, args.SongId);
    }

    public void SelectSong(EntityUid uid, JukeboxComponent component, ProtoId<JukeboxPrototype> songId)
    {
        if (!Audio.IsPlaying(component.AudioStream))
        {
            component.SelectedSongId = songId;
            DirectSetVisualState(uid, JukeboxVisualState.Select);
            component.Selecting = true;
            component.AudioStream = Audio.Stop(component.AudioStream);
        }
        if (!CanPlay(uid, component))
            return;

        component.SelectedSongId = args.SongId;
        DirectSetVisualState(uid, JukeboxVisualState.Select);
        component.Selecting = true;
        Restart(uid, component);

        Dirty(uid, component);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<JukeboxComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Selecting)
            {
                comp.SelectAccumulator += frameTime;
                if (comp.SelectAccumulator >= 0.5f)
                {
                    comp.SelectAccumulator = 0f;
                    comp.Selecting = false;

                    TryUpdateVisualState(uid, comp);
                }
            }
        }
    }

    // <Estação Pirata volume slider>
    private void SetJukeboxVolume(EntityUid uid, JukeboxComponent component, float volume)
    {
        component.Volume = volume;
        Dirty(uid, component);
    }
    // </Estação Pirata volume slider>

    private void OnComponentShutdown(EntityUid uid, JukeboxComponent component, ComponentShutdown args)
    {
        component.AudioStream = Audio.Stop(component.AudioStream);
    }

    private void DirectSetVisualState(EntityUid uid, JukeboxVisualState state)
    {
        _appearanceSystem.SetData(uid, JukeboxVisuals.VisualState, state);
    }

    private void TryUpdateVisualState(EntityUid uid, JukeboxComponent? jukeboxComponent = null)
    {
        if (!Resolve(uid, ref jukeboxComponent))
            return;

        var finalState = JukeboxVisualState.On;

        if (!this.IsPowered(uid, EntityManager))
        {
            finalState = JukeboxVisualState.Off;
        }

        _appearanceSystem.SetData(uid, JukeboxVisuals.VisualState, finalState);
    }

    private bool CanPlay(EntityUid uid, JukeboxComponent component)
    {

        if (component.NeedsBattery)
        {
            if (!_toggle.IsActivated(uid))
                return false;

            if (!_powerCell.HasActivatableCharge(uid))
                return false;
        }

        return true;

    }

    private void OnToggled(Entity<JukeboxComponent> ent, ref ItemToggledEvent args)
    {
        if (!ent.Comp.NeedsBattery)
            return;

        if (args.Activated)
            return;

        Stop(ent);
    }
}
