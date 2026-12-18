// SPDX-FileCopyrightText: 2026 Dumont Station Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Shared.Genetics;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server.Genetics.System;

/// <summary>
/// Handles the "Spatial Instability" gene. Unlike the generic
/// <see cref="Content.Server.Physics.Controllers.ChaoticJumpSystem"/>, this
/// system spawns the bluespace pulse and the teleport sounds at both ends of
/// the jump, mirroring the bluespace anomaly.
/// </summary>
public sealed class SpatialInstabilityGenSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    public override void Initialize()
    {
        base.Initialize();

        // ComponentInit also fires when the gene is injected at runtime, so the
        // first jump is never scheduled from a stale default timestamp.
        SubscribeLocalEvent<SpatialInstabilityGenComponent, ComponentInit>(OnInit);
    }

    private void OnInit(Entity<SpatialInstabilityGenComponent> ent, ref ComponentInit args)
        => ScheduleNextJump(ent.Comp);

    private void ScheduleNextJump(SpatialInstabilityGenComponent comp)
        => comp.NextJumpTime = _timing.CurTime +
            TimeSpan.FromSeconds(_random.NextFloat(comp.JumpMinInterval, comp.JumpMaxInterval));

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<SpatialInstabilityGenComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.NextJumpTime > _timing.CurTime)
                continue;

            Jump(uid, comp);
            ScheduleNextJump(comp);
        }
    }

    private void Jump(EntityUid uid, SpatialInstabilityGenComponent comp)
    {
        var xform = Transform(uid);
        var startPos = _transform.GetWorldPosition(uid);
        var direction = _random.NextAngle();
        var range = _random.NextFloat(comp.RangeMin, comp.RangeMax);
        var ray = new CollisionRay(startPos, direction.ToVec(), comp.CollisionMask);
        var hit = _physics.IntersectRay(xform.MapID, ray, range, uid, returnOnFirstHit: false).FirstOrNull();

        Vector2 targetPos;
        if (hit != null)
        {
            // Stop slightly before the wall so the carrier does not land inside it.
            targetPos = hit.Value.HitPos;
            targetPos = new Vector2(
                targetPos.X - (float) Math.Cos(direction),
                targetPos.Y - (float) Math.Sin(direction));
        }
        else
        {
            targetPos = new Vector2(
                startPos.X + range * (float) Math.Cos(direction),
                startPos.Y + range * (float) Math.Sin(direction));
        }

        // Bluespace anomaly visual: a cyan pulse and a teleport burst where the
        // carrier leaves...
        Spawn(comp.Effect, xform.Coordinates);
        Spawn(comp.BurstEffect, xform.Coordinates);
        _audio.PlayPvs(comp.DepartureSound, uid);

        _transform.SetWorldPosition(uid, targetPos);

        // ...and another pair where they reappear.
        Spawn(comp.Effect, Transform(uid).Coordinates);
        Spawn(comp.BurstEffect, Transform(uid).Coordinates);
        _audio.PlayPvs(comp.ArrivalSound, uid);
    }
}
