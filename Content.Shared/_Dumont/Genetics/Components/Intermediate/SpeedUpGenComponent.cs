using Robust.Shared.Serialization;

namespace Content.Shared.Genetics;

[RegisterComponent]
public sealed partial class SpeedUpGenComponent : Component
{
    /// <summary>
    /// Multiplicative boost to the walk and sprint base speeds.
    /// </summary>
    [DataField]
    public float SpeedModifier = 1.25f;

    /// <summary>
    /// Fraction of incoming damage repeated back as extra damage taken.
    /// Zero disables the hidden fatigue debuff (used by the Flash recipe gene).
    /// </summary>
    [DataField]
    public float DamageBonus = 0.2f;
}
