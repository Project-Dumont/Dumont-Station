using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Genetics;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server.Genetics.System;

/// <summary>
/// Neotenia: whenever a body part is removed from a carrier, a fresh copy of
/// the same part prototype regrows in the same slot after a delay.
/// </summary>
public sealed class NeoteniaGenSystem : EntitySystem
{
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly IEntityManager _entities = default!;
    [Dependency] private readonly IGameTiming _timing = default!;

    /// <summary>
    /// How long after a part is removed it takes to regrow.
    /// </summary>
    public static readonly TimeSpan RegrowthDelay = TimeSpan.FromMinutes(2);

    private sealed record PendingRegrowth(EntityUid Body, string Slot, string PartProto, TimeSpan Due);

    private readonly List<PendingRegrowth> _pending = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NeoteniaGenComponent, BodyPartRemovedEvent>(OnPartRemoved);
    }

    private void OnPartRemoved(Entity<NeoteniaGenComponent> ent, ref BodyPartRemovedEvent args)
    {
        // Root parts (torso/head-primary) have no parent slot; a body that
        // loses them is dead anyway, so there is nothing to regrow into.
        if (args.Part.Comp.ParentSlot is not { } parentSlot)
            return;

        var proto = _entities.GetComponent<MetaDataComponent>(args.Part).EntityPrototype?.ID;
        if (proto is null)
            return;

        // BodyPartRemovedEvent carries the container ID (e.g.
        // "body_part_slot-left arm"), while BodyPartComponent.Children is
        // keyed by the slot ID ("left arm"). Store the slot ID so the
        // regrowth can find the parent slot later.
        _pending.Add(new PendingRegrowth(ent.Owner, parentSlot.Id, proto, _timing.CurTime + RegrowthDelay));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_pending.Count == 0)
            return;

        var now = _timing.CurTime;
        for (var i = _pending.Count - 1; i >= 0; i--)
        {
            if (_pending[i].Due > now)
                continue;

            var entry = _pending[i];
            _pending.RemoveAt(i);
            TryRegrow(entry);
        }
    }

    private void TryRegrow(PendingRegrowth entry)
    {
        if (TerminatingOrDeleted(entry.Body) || !HasComp<NeoteniaGenComponent>(entry.Body))
            return;

        if (!_prototype.HasIndex<EntityPrototype>(entry.PartProto))
            return;

        // Find the parent part that owns the empty slot. If no part owns the
        // slot (the parent itself was also lost), the limb chain is gone and
        // regrowth is impossible.
        //
        // GetBodyChildren() only yields children, so the root part (chest) has
        // to be checked separately: arms, legs and the head are attached
        // directly to it.
        EntityUid? parent = null;
        if (_body.TryGetRootPart(entry.Body, out var rootPart) &&
            rootPart.Value.Comp.Children.ContainsKey(entry.Slot))
        {
            parent = rootPart.Value.Owner;
        }
        else
        {
            foreach (var (partUid, partComp) in _body.GetBodyChildren(entry.Body))
            {
                if (!partComp.Children.ContainsKey(entry.Slot))
                    continue;

                parent = partUid;
                break;
            }
        }

        if (parent is null)
            return;

        // Slot already filled again (reattached/replaced externally).
        if (_containers.TryGetContainer(parent.Value, SharedBodySystem.GetPartSlotContainerId(entry.Slot),
                out var container) && container.ContainedEntities.Count > 0)
            return;

        // Fresh copy of the same part, exactly as before the loss.
        var coords = _entities.GetComponent<TransformComponent>(entry.Body).Coordinates;
        var newPart = Spawn(entry.PartProto, coords);
        _body.AttachPart(parent.Value, entry.Slot, newPart);
    }
}
