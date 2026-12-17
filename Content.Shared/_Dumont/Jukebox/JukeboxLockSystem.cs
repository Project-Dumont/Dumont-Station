using Content.Shared.Popups;
using Content.Shared.UserInterface;
using JukeboxComponent = Content.Shared.Audio.Jukebox.JukeboxComponent;

namespace Content.Shared._Dumont.Jukebox;

/// <summary>
/// A jukebox locked through Jukefy won't open its own menu, only Jukefy can change the songs.
/// </summary>
public sealed partial class JukeboxLockSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<JukeboxComponent, ActivatableUIOpenAttemptEvent>(OnOpenAttempt);
    }

    private void OnOpenAttempt(EntityUid uid, JukeboxComponent component, ActivatableUIOpenAttemptEvent args)
    {
        if (args.Cancelled || !component.Locked)
            return;

        args.Cancel();
        _popup.PopupClient(Loc.GetString("jukebox-locked-message"), uid, args.User);
    }
}
