
using Robust.Shared.Localization;
using Content.Shared._Shitmed.Targeting;

namespace Content.Shared._Dumont.Interaction;

/// <summary>
/// A component for making an entity require a certain body part targeting to be used on another entity with
/// HumanoidAppearance component.
/// </summary>
[RegisterComponent]
public sealed partial class TargetInteractionComponent : Component
{
    [DataField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TargetBodyPart BodyPart = TargetBodyPart.All;

    /// <summary>
    /// Time delay between interactions to avoid spam.
    /// </summary>
    [DataField]
    [ViewVariables(VVAccess.ReadWrite)]
    public TimeSpan Delay = TimeSpan.FromSeconds(0.3);

    [ViewVariables(VVAccess.ReadOnly)]
    public TimeSpan? LastUsed;

    /// <summary>
    /// The message to display in case of failure to the user. 
    /// </summary>
    [DataField]
    [ViewVariables(VVAccess.ReadWrite)]
    public LocId FailureMessage = string.Empty;

    /// <summary>
    /// The message to showcase to OTHERS when failing. Null for none.
    /// </summary>
    [DataField]
    [ViewVariables(VVAccess.ReadWrite)]
    public LocId? FailureMessageExternal;

    /// <summary>
    /// Whether the check also runs on when the target is the same as the user. 
    /// i.e when you use an item on yourself 
    /// </summary>
    [DataField]
    [ViewVariables(VVAccess.ReadWrite)]
    public bool DoToSelf = false;
}