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
using System.Net.Security;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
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
using JukeboxComponent = Content.Shared.Audio.Jukebox.JukeboxComponent;

namespace Content.Server.Audio.Jukebox;


public sealed class JukeboxSystem : SharedJukeboxSystem
{
    [Dependency] private IPrototypeManager _protoManager = default!;
    [Dependency] private AppearanceSystem _appearanceSystem = default!;
    [Dependency] private PowerCellSystem _powerCell = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;

    [Dependency] private IRobustRandom _random = default!;

    [Dependency] private ITimerManager _timerManager = default!;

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
    }

    private void OnJukeboxToggleLoop(Entity<JukeboxComponent> ent, ref JukeboxToggleLoopMessage msg)
    {
        ent.Comp.DoLoop = !ent.Comp.DoLoop;

        Dirty(ent);
        UpdateLoopingBehaviour(ent);
    }

    private void UpdateLoopingBehaviour(Entity<JukeboxComponent> ent)
    {
        if (!Exists(ent.Comp.AudioStream))
            return;

        var stream = ent.Comp.AudioStream.Value;
        if (!TryComp<AudioComponent>(stream, out var audioComp))
            return;

        audioComp.Looping = ent.Comp.DoLoop;
        audioComp.Params = audioComp.Params.WithLoop(ent.Comp.DoLoop);
        DirtyField(stream, audioComp, nameof(AudioComponent.Params));

        if (ent.Comp.DoLoop)
        {
            RemComp<TimedDespawnComponent>(stream);
        }
        else if (audioComp.State == AudioState.Playing)
        {
            Audio.SetState(stream, AudioState.Playing, force: true, component: audioComp);
        }
    }

    private void OnJukeboxToggleShuffle(Entity<JukeboxComponent> ent, ref JukeboxToggleShuffleMessage msg)
    {
        ent.Comp.DoShuffle = !ent.Comp.DoShuffle;
        Dirty(ent);
    }

    private void OnSongFinished(EntityUid uid, JukeboxComponent component)
    {
        if (component.DoLoop)
            return;

        if (!component.DoShuffle)
            return;

        component.SelectedSongId = SelectRandomSong();

        component.AudioStream = Audio.Stop(component.AudioStream);
        JukeboxPlay(uid, component);
    }

    private ProtoId<JukeboxPrototype> SelectRandomSong()
    {
        var protos = EnumeratePrototypes<JukeboxPrototype>();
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

        CreateFinishTimer(uid, component);
        UpdateLoopingBehaviour(Entity(uid, component));
    }

    private void CreateFinishTimer(EntityUid uid, JukeboxComponent comp)
    {
        if (comp.SongTimerCancellationToken is not null)
        {
            comp.SongTimerCancellationToken.Cancel();
            comp.SongTimerCancellationToken.Dispose();
        }

        if (!Exists(comp.AudioStream))
            return;

        if (!TryComp<AudioComponent>(comp.AudioStream!, out var audioComp))
            return;

        var total = Audio.GetAudioLength(new ResolvedPathSpecifier(audioComp.FileName)).TotalMilliseconds;
        var elapsed = TimeSpan.FromSeconds(audioComp.PlaybackPosition).TotalMilliseconds;

        comp.SongTimerCancellationToken = new CancellationTokenSource();

        var timer = new Timer(
            (int)(total - elapsed),
            false,
            () => OnSongFinished(uid, comp)
        );
        _timerManager.AddTimer(timer, comp.SongTimerCancellationToken.Token);        
    }

    private void OnJukeboxPause(Entity<JukeboxComponent> ent, ref JukeboxPauseMessage args)
    {
        Audio.SetState(ent.Comp.AudioStream, AudioState.Paused);
        ent.Comp.SongTimerCancellationToken?.Cancel();
        ent.Comp.SongTimerCancellationToken?.Dispose();
    }

    private void OnJukeboxSetTime(EntityUid uid, JukeboxComponent component, JukeboxSetTimeMessage args)
    {
        if (TryComp(args.Actor, out ActorComponent? actorComp))
        {
            var offset = actorComp.PlayerSession.Channel.Ping * 1.5f / 1000f;
            Audio.SetPlaybackPosition(component.AudioStream, args.SongTime + offset);
        }
    }

    // <Estação Pirata volume slider>
    private void OnJukeboxSetVolume(EntityUid uid, JukeboxComponent component, JukeboxSetVolumeMessage args)
    {
        SetJukeboxVolume(uid, component, args.Volume);

        if (!TryComp<AudioComponent>(component.AudioStream, out var audioComponent))
            return;

        Audio.SetVolume(component.AudioStream, MapToRange(args.Volume, component.MinSlider, component.MaxSlider, component.MinVolume, component.MaxVolume));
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
        Stop(entity);
    }

    private void Stop(Entity<JukeboxComponent> entity)
    {
        Audio.SetState(entity.Comp.AudioStream, AudioState.Stopped);

        entity.Comp.SongTimerCancellationToken?.Cancel();
        entity.Comp.SongTimerCancellationToken?.Dispose();

        Dirty(entity);
    }

    private void OnJukeboxSelected(EntityUid uid, JukeboxComponent component, JukeboxSelectedMessage args)
    {
        if (!Audio.IsPlaying(component.AudioStream))
        {
            component.SelectedSongId = args.SongId;
            DirectSetVisualState(uid, JukeboxVisualState.Select);
            component.Selecting = true;
            component.AudioStream = Audio.Stop(component.AudioStream);
        }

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
