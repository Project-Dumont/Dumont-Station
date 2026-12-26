using Content.Shared.Popups;
using Content.Shared.Interaction;
using Content.Shared.Humanoid;
using Content.Shared._Shitmed.Targeting;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Shared._Dumont.Interaction;
public sealed partial class SharedTargetInteractionSystem : EntitySystem
{
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<TargetInteractionComponent, BeforeRangedInteractEvent>(OnInteract);
    }

    private void OnInteract(Entity<TargetInteractionComponent> ent, ref BeforeRangedInteractEvent args)
    {
        if (args.Target is not { } target)
            return;

        if (CanInteract(args.User, target, ent.Comp))
            return;

        args.Handled = true;
    }

    /// <summary>
    /// Checks targeting for the user on the target.
    /// </summary>
    /// <param name="user"></param>
    /// <returns>True if the user cannot interact, true if it can and is, and false if it can and is not.</returns>

    private bool CanInteract(EntityUid user, EntityUid target, TargetInteractionComponent comp)
    {
        if (!HasComp<HumanoidAppearanceComponent>(target))
            return true;

        if (!TryComp<TargetingComponent>(user, out var targeting))
            return true;

        if (user == target && !comp.DoToSelf)
            return true;

        if ((targeting.Target & comp.BodyPart) == 0)
        {
            HandlePopup(user, target, comp);
            return false;
        }

        return true;
    }

    private void HandlePopup(EntityUid user, EntityUid target, TargetInteractionComponent comp)
    {
        if (_timing.CurTime < comp.LastUsed + comp.Delay)
            return;

        _popup.PopupPredictedCursor(
            Loc.GetString("target-interaction-generic-popup", ("bodyPart", Loc.GetString(comp.FailureMessage))),
            user);

        if (comp.FailureMessageExternal is not { } extMsg)
            return;

        _popup.PopupEntity(Loc.GetString(extMsg), user, Filter.PvsExcept(user), true);
        comp.LastUsed = _timing.CurTime;
    }
}