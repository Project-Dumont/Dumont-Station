using Robust.Shared.Audio;

namespace Content.Shared.Genetics;

/// <summary>
/// Plays the beam sound and then a recharge sound after the owning gun fires.
/// Used by the laser eyes mutation so the character audibly cycles back to a
/// ready state, instead of relying on the gun's own predicted shot sound (the
/// private gun is not predicted by the client, so the shooter would not hear it).
/// </summary>
[RegisterComponent]
public sealed partial class LaserEyesReloadSoundComponent : Component
{
    /// <summary>
    /// Beam sound, played by this component to every player in view so the
    /// shooter hears their own shot.
    /// </summary>
    [DataField]
    public SoundSpecifier? ShotSound =
        new SoundPathSpecifier("/Audio/Weapons/Guns/Gunshots/laser_cannon.ogg");

    /// <summary>
    /// Recharge chirp played once the beam sound is over.
    /// </summary>
    [DataField]
    public SoundSpecifier? Sound =
        new SoundPathSpecifier("/Audio/_Goobstation/Weapons/Effects/energy_reload.ogg")
        {
            Params = AudioParams.Default.WithVolume(-4f),
        };

    /// <summary>
    /// Seconds between the shot and the recharge chirp. The beam sound is
    /// roughly 1.25s long, so the chirp starts as it fades out.
    /// </summary>
    [DataField]
    public float Delay = 1f;
}
