using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Shared._Starlight.EntityEffects.Effects.Scent;

/// <inheritdoc cref="EntityEffect"/>
public sealed partial class ForceSneeze : EventEntityEffect<ForceSneeze>
{
    [DataField]
    public TimeSpan Lockout = TimeSpan.FromSeconds(12);

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => null;
}
