using Content.Server.Audio.Jukebox;
using Content.Server.CartridgeLoader;
using Content.Server.Power.EntitySystems;
using Content.Shared._Dumont.CartridgeLoader.Cartridges;
using Content.Shared.Audio.Jukebox;
using Content.Shared.CartridgeLoader;
using Content.Shared.Popups;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using JukeboxComponent = Content.Shared.Audio.Jukebox.JukeboxComponent;

namespace Content.Server._Dumont.CartridgeLoader.Cartridges;

public sealed partial class JukeboxRemoteCartridgeSystem : EntitySystem
{
    [Dependency] private CartridgeLoaderSystem _cartridge = default!;
    [Dependency] private JukeboxSystem _jukebox = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const float UpdateInterval = 1f;

    private float _accumulator;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<JukeboxRemoteCartridgeComponent, CartridgeUiReadyEvent>(OnUiReady);
        SubscribeLocalEvent<JukeboxRemoteCartridgeComponent, CartridgeAfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<JukeboxRemoteCartridgeComponent, CartridgeMessageEvent>(OnMessage);
    }

    private void OnAfterInteract(Entity<JukeboxRemoteCartridgeComponent> ent, ref CartridgeAfterInteractEvent args)
    {
        if (args.InteractEvent.Handled || !args.InteractEvent.CanReach || args.InteractEvent.Target is not { } target)
            return;

        if (!HasComp<JukeboxComponent>(target))
            return;

        ent.Comp.LinkedJukebox = target;
        args.InteractEvent.Handled = true;

        _audio.PlayEntity(ent.Comp.LinkSound, args.InteractEvent.User, target);
        _popup.PopupCursor(Loc.GetString("jukebox-remote-linked", ("device", Name(target))), args.InteractEvent.User);

        UpdateUiState(ent, args.Loader);
    }

    private void OnUiReady(Entity<JukeboxRemoteCartridgeComponent> ent, ref CartridgeUiReadyEvent args)
    {
        UpdateUiState(ent, args.Loader);
    }

    private void OnMessage(Entity<JukeboxRemoteCartridgeComponent> ent, ref CartridgeMessageEvent args)
    {
        if (args is not JukeboxRemoteMessage msg)
            return;

        var loader = GetEntity(args.LoaderUid);

        if (msg.Action == JukeboxRemoteAction.Unlink)
        {
            ent.Comp.LinkedJukebox = null;
            UpdateUiState(ent, loader);
            return;
        }

        // Commands are only accepted while the jukebox is reachable and powered.
        // Everything coming from the client is re-validated here.
        var status = GetStatus(ent, loader, out var jukeboxUid, out var jukeboxComp);

        if (jukeboxComp == null)
        {
            UpdateUiState(ent, loader);
            return;
        }

        // Locking only needs the signal, not power sop a jukebox without power can still be locked.
        if (msg.Action == JukeboxRemoteAction.ToggleLock)
        {
            if (status is JukeboxRemoteStatus.Connected or JukeboxRemoteStatus.NoPower)
            {
                var locked = !jukeboxComp.Locked;
                _jukebox.SetLocked(jukeboxUid, jukeboxComp, locked);
                _popup.PopupEntity(
                    Loc.GetString(locked ? "jukebox-remote-locked" : "jukebox-remote-unlocked"),
                    jukeboxUid,
                    args.Actor);
            }

            UpdateUiState(ent, loader);
            return;
        }

        if (status != JukeboxRemoteStatus.Connected)
        {
            UpdateUiState(ent, loader);
            return;
        }

        switch (msg.Action)
        {
            case JukeboxRemoteAction.Play:
                _jukebox.Play(jukeboxUid, jukeboxComp);
                break;
            case JukeboxRemoteAction.Pause:
                _jukebox.Pause((jukeboxUid, jukeboxComp));
                break;
            case JukeboxRemoteAction.Stop:
                _jukebox.Stop((jukeboxUid, jukeboxComp));
                break;
            case JukeboxRemoteAction.SelectSong:
                if (msg.SongId != null && _proto.HasIndex<JukeboxPrototype>(msg.SongId))
                    _jukebox.SelectSong(jukeboxUid, jukeboxComp, msg.SongId);
                break;
            case JukeboxRemoteAction.SetVolume:
                _jukebox.SetVolume(jukeboxUid, jukeboxComp, msg.Volume);
                break;
            case JukeboxRemoteAction.Seek:
                var length = GetSongLength(ent, jukeboxComp.SelectedSongId);
                if (float.IsFinite(msg.Time) && length > 0f && GetActiveAudio(jukeboxComp) != null)
                    _jukebox.SetTime(jukeboxComp, Math.Clamp(msg.Time, 0f, length));
                break;
        }

        UpdateUiState(ent, loader);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < UpdateInterval)
            return;

        _accumulator = 0f;

        // Only remotes that are linked and currently open on a PDA need refreshing, so the UI
        // reflects walking out of range, someone else changing the song, power loss, etc.
        var query = EntityQueryEnumerator<JukeboxRemoteCartridgeComponent, CartridgeComponent>();
        while (query.MoveNext(out var uid, out var comp, out var cartridge))
        {
            if (comp.LinkedJukebox == null || cartridge.LoaderUid is not { } loader)
                continue;

            if (!TryComp<CartridgeLoaderComponent>(loader, out var loaderComp) || loaderComp.ActiveProgram != uid)
                continue;

            var state = BuildState((uid, comp), loader);
            if (comp.LastState != null && comp.LastState.SameAs(state))
                continue;

            comp.LastState = state;
            _cartridge.UpdateCartridgeUiState(loader, state);
        }
    }

    private JukeboxRemoteStatus GetStatus(
        Entity<JukeboxRemoteCartridgeComponent> ent,
        EntityUid loader,
        out EntityUid jukeboxUid,
        out JukeboxComponent? jukeboxComp)
    {
        jukeboxUid = default;
        jukeboxComp = null;

        if (ent.Comp.LinkedJukebox is not { } linked
            || TerminatingOrDeleted(linked)
            || !TryComp(linked, out JukeboxComponent? comp))
        {
            ent.Comp.LinkedJukebox = null;
            return JukeboxRemoteStatus.Unlinked;
        }

        jukeboxUid = linked;
        jukeboxComp = comp;

        if (!InRange(loader, linked, ent.Comp.Range))
            return JukeboxRemoteStatus.OutOfRange;

        if (!this.IsPowered(linked, EntityManager))
            return JukeboxRemoteStatus.NoPower;

        return JukeboxRemoteStatus.Connected;
    }

    private bool InRange(EntityUid loader, EntityUid jukebox, float range)
    {
        var loaderPos = _transform.GetMapCoordinates(loader);
        var jukeboxPos = _transform.GetMapCoordinates(jukebox);

        return loaderPos.MapId == jukeboxPos.MapId
               && (loaderPos.Position - jukeboxPos.Position).Length() <= range;
    }

    private JukeboxRemoteUiState BuildState(Entity<JukeboxRemoteCartridgeComponent> ent, EntityUid loader)
    {
        var status = GetStatus(ent, loader, out var jukeboxUid, out var jukeboxComp);

        if (jukeboxComp == null)
            return new JukeboxRemoteUiState(JukeboxRemoteStatus.Unlinked, null, false, 0f);

        var song = jukeboxComp.SelectedSongId;
        var length = GetSongLength(ent, song);

        return new JukeboxRemoteUiState(
            status,
            song,
            _jukebox.IsPlaying(jukeboxComp),
            jukeboxComp.Volume,
            GetPosition(jukeboxComp, length),
            length,
            jukeboxComp.Locked,
            length > 0f && GetActiveAudio(jukeboxComp) != null);
    }

    private float GetSongLength(Entity<JukeboxRemoteCartridgeComponent> ent, ProtoId<JukeboxPrototype>? song)
    {
        if (song is not { } id || !_proto.TryIndex(id, out var proto))
            return 0f;

        if (ent.Comp.CachedSong != id.Id)
        {
            ent.Comp.CachedSong = id.Id;
            ent.Comp.CachedLength = (float) _audio.GetAudioLength(_audio.ResolveSound(proto.Path)).TotalSeconds;
        }

        return ent.Comp.CachedLength;
    }

    /// <summary>
    /// Where the song is right now, computed the same way the audio system does.
    /// </summary>
    private float GetPosition(JukeboxComponent jukebox, float length)
    {
        if (GetActiveAudio(jukebox) is not { } audio)
            return 0f;

        var now = audio.PauseTime ?? _timing.CurTime;
        return Math.Clamp((float) (now - audio.AudioStart).TotalSeconds, 0f, length);
    }

    private void UpdateUiState(Entity<JukeboxRemoteCartridgeComponent> ent, EntityUid loader)
    {
        var state = BuildState(ent, loader);
        ent.Comp.LastState = state;
        _cartridge.UpdateCartridgeUiState(loader, state);
    }

    private AudioComponent? GetActiveAudio(JukeboxComponent jukebox)
    {
        return TryComp(jukebox.AudioStream, out AudioComponent? audio) && audio.State != AudioState.Stopped
            ? audio
            : null;
    }
}
