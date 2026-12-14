using Robust.Shared.Audio;

namespace Content.Shared.Genetics;

/// <summary>
/// Plays a recharge sound after the owning gun fires. Used by the laser eyes
/// mutation so the character audibly cycles back to a ready state.
/// </summary>
[RegisterComponent]
public sealed partial class LaserEyesReloadSoundComponent : Component
{
    [DataField]
    public SoundSpecifier? Sound =
        new SoundPathSpecifier("/Audio/_Goobstation/Weapons/Effects/energy_reload.ogg")
        {
            Params = AudioParams.Default.WithVolume(-4f),
        };

    /// <summary>
    /// Seconds between the shot and the recharge chirp.
    /// </summary>
    [DataField]
    public float Delay = 0.4f;
}
