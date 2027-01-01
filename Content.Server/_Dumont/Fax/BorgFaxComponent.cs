namespace Content.Server._Dumont.Fax;

/// <summary>
/// Marks a fax machine that only works while is inside a cyborg.
/// Its fax name follows the cyborg's name, outside a cyborg it can not send or receive and does not answer pings.
/// </summary>
[RegisterComponent]
public sealed partial class BorgFaxComponent : Component
{
    /// <summary>
    /// Last known state, so the network is only touched when it changes.
    /// </summary>
    public bool? Online;
}
