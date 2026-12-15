using Content.Shared.GameTicking;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._Dumont.Saae;

/// <summary>
/// Plays S.A.A.E. announcement audio one at a time.
/// Anything that comes in while another announcement is playing waits in a queue.
/// </summary>
public sealed partial class SaaeAnnouncerSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    private static readonly TimeSpan Gap = TimeSpan.FromSeconds(1);

    private readonly record struct QueuedAnnouncement(ResolvedSoundSpecifier Sound, Filter Filter, AudioParams Params, string? Key, Action? Started);

    private readonly List<QueuedAnnouncement> _queue = new();
    private TimeSpan _busyUntil;
    private EntityUid? _current;
    private string? _currentKey;

    /// <summary>
    /// Nothing is playing and nothing is waiting.
    /// </summary>
    public bool Idle => _queue.Count == 0 && _timing.CurTime >= _busyUntil;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_queue.Count == 0 || _timing.CurTime < _busyUntil)
            return;

        var next = _queue[0];
        _queue.RemoveAt(0);
        Start(next.Sound, next.Filter, next.Params, next.Key);
        next.Started?.Invoke();
    }

    [SubscribeLocalEvent]
    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _queue.Clear();
        _busyUntil = TimeSpan.Zero;
        _current = null;
        _currentKey = null;
    }

    /// <summary>
    /// Plays an announcement now if nothing else is playing, otherwise queues it.
    /// A queued announcement with the same <paramref name="key"/> is replaced, so only the latest one plays.
    /// <paramref name="started"/> gets called once it actually starts playing.
    /// </summary>
    public void Play(SoundSpecifier? sound, Filter filter, AudioParams? audioParams = null, string? key = null, Action? started = null)
    {
        if (sound == null)
            return;

        var resolved = _audio.ResolveSound(sound);
        var finalParams = audioParams ?? sound.Params;
        if (_queue.Count == 0 && _timing.CurTime >= _busyUntil)
        {
            Start(resolved, filter, finalParams, key);
            started?.Invoke();
            return;
        }

        if (key != null)
            _queue.RemoveAll(queued => queued.Key == key);

        _queue.Add(new QueuedAnnouncement(resolved, filter, finalParams, key, started));
    }

    /// <summary>
    /// Plays an announcement right away, cutting whatever announcement is playing, and holds the queue for <paramref name="hold"/>.
    /// </summary>
    public (EntityUid Entity, AudioComponent Component)? PlayNow(SoundSpecifier sound, Filter filter, TimeSpan hold)
    {
        _audio.Stop(_current);
        _current = null;
        _currentKey = null;
        _busyUntil = _timing.CurTime + hold;
        return _audio.PlayGlobal(sound, filter, true);
    }

    /// <summary>
    /// Stops an announcement started with <see cref="PlayNow"/> and lets the queue continue.
    /// </summary>
    public void Stop(EntityUid? audio)
    {
        _audio.Stop(audio);
        _busyUntil = _timing.CurTime;
    }

    /// <summary>
    /// Cuts the announcement with this <paramref name="key"/> if it's playing and drops any queued one.
    /// </summary>
    public void Stop(string key)
    {
        _queue.RemoveAll(queued => queued.Key == key);
        if (_currentKey != key || _timing.CurTime >= _busyUntil)
            return;

        _current = _audio.Stop(_current);
        _currentKey = null;
        _busyUntil = _timing.CurTime;
    }

    private void Start(ResolvedSoundSpecifier sound, Filter filter, AudioParams audioParams, string? key)
    {
        _current = _audio.PlayGlobal(sound, filter, true, audioParams)?.Entity;
        _currentKey = key;
        _busyUntil = _timing.CurTime + _audio.GetAudioLength(sound) + Gap;
    }
}
