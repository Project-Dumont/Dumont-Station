// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Shared.Genetics;
using Robust.Client.Graphics;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client.Genetics.System;

/// <summary>
///     Desenha a aura de absorção de luz (Bioscotocronia) sobre o mundo, depois da
///     iluminação. Por ser só um overlay aditivo de preto com alpha, ela não
///     interfere no cálculo de luz e acompanha o portador sem piscar.
/// </summary>
public sealed class AntiGlowAuraOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> AuraShader = "AntiGlowAura";

    [Dependency] private readonly IEntityManager _entity = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private readonly SharedContainerSystem _container;
    private readonly ShaderInstance _shader;
    private readonly SharedTransformSystem _transform;
    private readonly List<AuraTarget> _targets = new();

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    public AntiGlowAuraOverlay()
    {
        IoCManager.InjectDependencies(this);
        _shader = _proto.Index(AuraShader).InstanceUnique();
        _container = _entity.System<SharedContainerSystem>();
        _transform = _entity.System<SharedTransformSystem>();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        _targets.Clear();

        if (args.Viewport.Eye == null)
            return false;

        var mapId = args.MapId;
        var worldBounds = args.WorldBounds;
        var query = _entity.EntityQueryEnumerator<AntiGlowAuraComponent, TransformComponent>();

        while (query.MoveNext(out var uid, out var aura, out var xform))
        {
            if (xform.MapID != mapId || aura.Radius <= 0f || aura.Strength <= 0f)
                continue;

            if (_container.IsEntityInContainer(uid))
                continue;

            var center = _transform.GetWorldPosition(xform);
            if (!worldBounds.Enlarged(aura.Radius).Contains(center))
                continue;

            _targets.Add(new AuraTarget(center, aura.Radius, aura.Color, aura.Strength));
        }

        return _targets.Count > 0;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        handle.SetTransform(Matrix3x2.Identity);

        foreach (var target in _targets)
        {
            _shader.SetParameter("auraColor", target.Color);
            _shader.SetParameter("auraStrength", target.Strength);

            var size = new Vector2(target.Radius * 2f, target.Radius * 2f);
            handle.UseShader(_shader);
            handle.DrawRect(Box2.CenteredAround(target.Position, size), Color.White);
        }

        handle.UseShader(null);
        handle.SetTransform(Matrix3x2.Identity);
    }

    private readonly record struct AuraTarget(Vector2 Position, float Radius, Color Color, float Strength);
}
