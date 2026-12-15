// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;

namespace Content.Goobstation.Server.Blob.GameTicking;

public sealed partial class BlobRuleSystem
{
    [Dependency] private SharedAudioSystem _audio = default!;

    private void UpdateCriticalAudio(BlobRuleComponent comp)
    {
        if (comp.CriticalAudioStation is not { } station)
            return;

        // level got changed or the station is gone, just play it
        if (!TerminatingOrDeleted(station) &&
            _alertLevelSystem.GetLevel(station) == StationAlertCritical &&
            (_alertLevelSystem.GetLevelElapsed(station) ?? TimeSpan.Zero) < comp.CriticalAudioDelay)
            return;

        comp.CriticalAudioStation = null;
        if (comp.CriticalAudio != null)
            _audio.PlayGlobal(comp.CriticalAudio, Filter.Broadcast(), true, AudioParams.Default.WithVolume(-2f));
    }
}
