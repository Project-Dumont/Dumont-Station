using Robust.Shared.Audio;

namespace Content.Shared.Genetics;

/// <summary>
/// Plays the beam sound, then a recharge chirp, after the owning gun fires.
/// Used by the laser eyes gene because the hidden gun is not client-predicted,
/// so its own shot sound never reaches the shooter.
/// </summary>
[RegisterComponent]
public sealed partial class LaserEyesReloadSoundComponent : Component
{
    [DataField]
    public SoundSpecifier? ShotSound =
        new SoundPathSpecifier("/Audio/Weapons/Guns/Gunshots/laser_cannon.ogg");

    [DataField]
    public SoundSpecifier? Sound =
        new SoundPathSpecifier("/Audio/_Goobstation/Weapons/Effects/energy_reload.ogg")
        {
            Params = AudioParams.Default.WithVolume(-4f),
        };

    /// <summary>Seconds between the shot and the recharge chirp.</summary>
    [DataField]
    public float Delay = 1f;
}
