using Content.Client.UserInterface.Fragments;
using Content.Shared._Dumont.CartridgeLoader.Cartridges;
using Content.Shared.CartridgeLoader;
using Robust.Client.UserInterface;

namespace Content.Client._Dumont.CartridgeLoader.Cartridges;

public sealed partial class JukeboxRemoteUi : UIFragment
{
    private JukeboxRemoteUiFragment? _fragment;
    private BoundUserInterface? _owner;

    public override Control GetUIFragmentRoot()
    {
        return _fragment!;
    }

    public override void Setup(BoundUserInterface ui, EntityUid? fragmentOwner)
    {
        if (_fragment is { Disposed: false } && _owner == ui)
            return;

        _owner = ui;
        _fragment = new JukeboxRemoteUiFragment();
        _fragment.OnMessage += message => ui.SendMessage(new CartridgeUiMessage(message));
    }

    public override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is not JukeboxRemoteUiState remoteState)
            return;

        _fragment?.UpdateState(remoteState);
    }
}
