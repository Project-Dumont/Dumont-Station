using Content.Server.Actions;
using Content.Shared._Starlight.Actions.Components;
using Content.Shared._Starlight.Actions.Events;
using Content.Shared.Alert;
using Content.Shared.Movement.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Starlight.Actions.EntitySystems;

public sealed class ZoomiesSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly ActionsSystem _actions = default!;
    [Dependency] private readonly AlertsSystem _alerts = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _speed = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ZoomiesComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<ZoomiesComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<ZoomiesComponent, RefreshMovementSpeedModifiersEvent>(OnRefreshMovementSpeed);
        SubscribeLocalEvent<ZoomiesActionEvent>(OnAction);
    }

    private void OnStartup(Entity<ZoomiesComponent> ent, ref ComponentStartup args)
    {
        _actions.AddAction(ent.Owner, ref ent.Comp.ActionEntity, ent.Comp.Action);
    }

    private void OnShutdown(Entity<ZoomiesComponent> ent, ref ComponentShutdown args)
    {
        _actions.RemoveAction(ent.Owner, ent.Comp.ActionEntity);
        if (ent.Comp.Active)
        {
            ent.Comp.Active = false;
            ent.Comp.EffectEndTime = null;
            _speed.RefreshMovementSpeedModifiers(ent.Owner);
            _alerts.ClearAlert(ent.Owner, ent.Comp.ZoomiesAlert);
        }
    }

    private void OnRefreshMovementSpeed(
        Entity<ZoomiesComponent> ent,
        ref RefreshMovementSpeedModifiersEvent args)
    {
        if (ent.Comp.SpeedModifier is { } modifier &&
            ent.Comp.EffectEndTime is { } endTime &&
            _timing.CurTime < endTime)
        {
            args.ModifySpeed(modifier);
        }
    }

    private void OnAction(ZoomiesActionEvent args)
    {
        if (args.Handled || !TryComp<ZoomiesComponent>(args.Performer, out var comp))
            return;

        comp.EffectEndTime = _timing.CurTime + comp.Duration;
        comp.Active = true;
        Dirty(args.Performer, comp);

        _speed.RefreshMovementSpeedModifiers(args.Performer);
        _alerts.ShowAlert(args.Performer, comp.ZoomiesAlert);
        args.Handled = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<ZoomiesComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!comp.Active || comp.EffectEndTime is not { } endTime || _timing.CurTime < endTime)
                continue;

            comp.Active = false;
            comp.EffectEndTime = null;
            Dirty(uid, comp);

            _speed.RefreshMovementSpeedModifiers(uid);
            _alerts.ClearAlert(uid, comp.ZoomiesAlert);
        }
    }
}
