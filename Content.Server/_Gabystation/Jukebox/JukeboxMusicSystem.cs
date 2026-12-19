// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: MIT

using Content.Shared._Gabystation.Jukebox;
using Content.Shared.Audio.Jukebox;
using Robust.Shared.Spawners;

namespace Content.Server._Gabystation.Jukebox;

public sealed class JukeboxMusicSystem : SharedJukeboxMusicSystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<JukeboxMusicComponent, ComponentRemove>(OnShutdown);
        SubscribeLocalEvent<JukeboxMusicComponent, TimedDespawnEvent>(OnFinish);
    }

    private void OnShutdown(Entity<JukeboxMusicComponent> music, ref ComponentRemove args)
    {
        if (!TryComp<JukeboxComponent>(music.Comp.Jukebox, out var jukebox))
            return;

        if (jukebox.AudioStream == music.Owner)
        {
            jukebox.AudioStream = null;
            Dirty(music.Comp.Jukebox, jukebox);
        }
    }

    private void OnFinish(Entity<JukeboxMusicComponent> music, ref TimedDespawnEvent args)
    {
        if (!TryComp<JukeboxComponent>(music.Comp.Jukebox, out var jukebox))
            return;

        if (jukebox.AudioStream != music.Owner)
            return;    

        var ev = new JukeboxSongFinishedEvent();
        RaiseLocalEvent(music.Comp.Jukebox, ev);
    }
}