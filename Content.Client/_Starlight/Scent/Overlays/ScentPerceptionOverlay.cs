using Content.Shared._Starlight.Scent.Components;
using Content.Shared.Eye.Blinding.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;

namespace Content.Client._Starlight.Scent.Overlays;

public sealed partial class ScentPerceptionOverlay : Overlay
{
    [Dependency] private IEntityManager _entityManager = default!;
    [Dependency] private IPlayerManager _playerManager = default!;

    private readonly SpriteSystem _sprite;
    private readonly TransformSystem _transform;
    private readonly ContainerSystem _container;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    public ScentPerceptionOverlay()
    {
        IoCManager.InjectDependencies(this);
        _sprite = _entityManager.System<SpriteSystem>();
        _transform = _entityManager.System<TransformSystem>();
        _container = _entityManager.System<ContainerSystem>();
        ZIndex = 1;
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        if (_playerManager.LocalSession?.AttachedEntity is not { } player ||
            !_entityManager.TryGetComponent(player, out EyeComponent? eye) ||
            args.Viewport.Eye != eye.Eye)
        {
            return false;
        }

        return _entityManager.TryGetComponent(player, out BlindableComponent? blindable) && blindable.IsBlind
               || _entityManager.TryGetComponent(player, out BlurryVisionComponent? blurry) && blurry.Magnitude > 0f;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var worldHandle = args.WorldHandle;
        var eyeRotation = args.Viewport.Eye?.Rotation ?? Angle.Zero;

        var query = _entityManager.EntityQueryEnumerator<ScentMarkerComponent, SpriteComponent, TransformComponent, MetaDataComponent>();
        while (query.MoveNext(out var uid, out _, out var sprite, out var xform, out var meta))
        {
            if (xform.MapID != args.MapId || !sprite.Visible || _container.IsEntityInContainer(uid, meta))
                continue;

            var (position, rotation) = _transform.GetWorldPositionRotation(xform);
            if (!args.WorldBounds.Contains(position))
                continue;

            _sprite.RenderSprite((uid, sprite), worldHandle, eyeRotation, rotation, position);
        }
    }
}
