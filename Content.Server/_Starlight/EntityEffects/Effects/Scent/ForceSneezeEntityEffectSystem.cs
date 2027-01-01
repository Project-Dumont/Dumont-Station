using Content.Shared._Starlight.EntityEffects.Effects.Scent;
using Content.Shared._Starlight.Scent;
using Content.Shared._Starlight.Scent.Components;
using Content.Shared._Starlight.Scent.Systems;
using Content.Shared.EntityEffects;

namespace Content.Server._Starlight.EntityEffects.Effects.Scent;

public sealed partial class ForceSneezeEntityEffectSystem : EntitySystem
{
    [Dependency] private readonly SharedScentSystem _scent = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ExecuteEntityEffectEvent<ForceSneeze>>(OnEffect);
    }

    private void OnEffect(ref ExecuteEntityEffectEvent<ForceSneeze> args)
    {
        if (!TryComp<SmellerComponent>(args.Args.TargetEntity, out var smeller))
            return;

        _scent.ForceSneeze((args.Args.TargetEntity, smeller), args.Effect.Lockout);
    }
}
