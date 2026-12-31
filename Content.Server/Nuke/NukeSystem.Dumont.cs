// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Dumont.Nuke;
using Content.Server._Dumont.Saae;
using Robust.Shared.Player;

namespace Content.Server.Nuke;

public sealed partial class NukeSystem
{
    [Dependency] private SaaeAnnouncerSystem _saae = default!;

    /// <summary>
    /// Returns true if the S.A.A.E. plays its own audio instead of the alert level sound.
    /// </summary>
    private bool SaaeArmed(EntityUid uid)
    {
        if (!TryComp<NukeSaaeComponent>(uid, out var saae))
            return false;

        var rearmed = saae.ArmedBefore;
        if (rearmed)
            _saae.Play(saae.RearmSound, GetSaaeFilter(uid), key: "alert");

        saae.ArmedBefore = true;
        return rearmed;
    }

    /// <summary>
    /// Plays the S.A.A.E. disarm audio, call it after the alert level changes so it doesn't get cut.
    /// </summary>
    private void SaaeDisarmed(EntityUid uid)
    {
        if (TryComp<NukeSaaeComponent>(uid, out var saae))
            _saae.Play(saae.DisarmSound, GetSaaeFilter(uid), key: "alert");
    }

    private Filter GetSaaeFilter(EntityUid uid)
    {
        var filter = _station.GetInOwningStation(uid);
        filter.AddPlayersByPvs(uid, entityManager: EntityManager);
        return filter;
    }
}
