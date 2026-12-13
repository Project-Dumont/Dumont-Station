// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Atmos.Components;
using Robust.Shared.Prototypes;

namespace Content.Shared.Construction.EntitySystems;

public sealed partial class AnchorableSystem
{
    /// <summary>
    /// Pipe layer an unstackable takes up, so devices on different layers can share a tile.
    /// Null means it blocks the whole tile.
    /// </summary>
    public AtmosPipeLayer? GetUnstackableLayer(EntityUid uid)
    {
        if (!TryComp<AtmosPipeLayersComponent>(uid, out var layers) || layers.PipeLayersLocked)
            return null;

        return layers.CurrentPipeLayer;
    }

    /// <inheritdoc cref="GetUnstackableLayer(EntityUid)"/>
    public AtmosPipeLayer? GetUnstackableLayer(EntityPrototype proto)
    {
        if (!proto.TryGetComponent<AtmosPipeLayersComponent>(out var layers, Factory) || layers.PipeLayersLocked)
            return null;

        return layers.CurrentPipeLayer;
    }

    private bool BlocksLayer(EntityUid uid, AtmosPipeLayer? layer)
    {
        return layer == null || GetUnstackableLayer(uid) is not { } other || other == layer;
    }
}
