// SPDX-FileCopyrightText: 2025 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Containers.ItemSlots;
using Content.Shared.Genetics;
using Content.Shared.Genetics.UI;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Dumont.Genetics.Ui;

[UsedImplicitly]
public sealed class DnaModifierBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private DnaModifierWindow? _window;

    public DnaModifierBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<DnaModifierWindow>();
        _window.ConfigurePortable(UiKey is DnaModifierUiKey.Portable);

        _window.OnGeneticMessage += SendMessage;

        _window.EjectButtonDisk.OnPressed += _ => SendMessage(
            new ItemSlotButtonPressedEvent(SharedDnaModifier.DiskSlotName));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (_window is not { Disposed: false })
            return;

        _window?.UpdateState((DnaModifierBoundUserInterfaceState)state);
    }
}
