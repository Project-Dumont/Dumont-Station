namespace Content.Server._Starlight.Scent.Components;

[RegisterComponent]
public sealed partial class CleansScentComponent : Component
{
    [DataField]
    public float CleanDelay = 6.0f;

    [DataField]
    public float MovementThreshold = 0.01f;
}
