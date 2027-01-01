// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.Graphics;

namespace Content.Client.Genetics.System;

/// <summary>
///     Mantém o overlay da aura de Bioscotocronia ativo no cliente; o próprio overlay
///     consulta quem tem o componente e só desenha quando existe algum portador visível.
/// </summary>
public sealed class AntiGlowAuraSystem : EntitySystem
{
    [Dependency] private readonly IOverlayManager _overlayMan = default!;

    private AntiGlowAuraOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay = new AntiGlowAuraOverlay();
        _overlayMan.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _overlayMan.RemoveOverlay(_overlay);
    }
}
