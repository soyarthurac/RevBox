namespace RevBox.Agent;

/// <summary>
/// Keeps a new song's position right while its player has not refreshed its timeline yet. Spotify for Windows can report
/// the new title before it sends a new timeline, so for a while Windows still gives the last song's position and the time
/// of that old update, and the position counted from it is far off (synced lyrics jump to the end, the bar is full). Until
/// a new timeline arrives, the new song's position is counted from the moment the title changed.
/// </summary>
internal sealed class MediaTrackClock
{
    private readonly Lock _gate = new();
    private string? _key;
    private DateTimeOffset _lastStamp;
    private DateTimeOffset? _staleStamp;
    private double _staleMs;
    private DateTimeOffset _staleAt;

    /// <param name="key">The player and song.</param>
    /// <param name="stamp">When the player last updated its timeline (LastUpdatedTime).</param>
    /// <param name="measuredMs">The position counted from that timeline, as usual.</param>
    public long PositionMs(string key, DateTimeOffset stamp, DateTimeOffset now, long measuredMs, bool playing, double rate, long durationMs)
    {
        lock (_gate)
        {
            if (key != _key)
            {
                // a song change without a new timeline: the one Windows has is still the last song's
                if (_key is not null && stamp == _lastStamp && stamp.Year > 2000)
                { _staleStamp = stamp; _staleMs = 0; _staleAt = now; }
                else _staleStamp = null;
                _key = key;
            }
            _lastStamp = stamp;
            if (_staleStamp is not { } stale || stamp != stale) { _staleStamp = null; return measuredMs; }
            var elapsed = (now - _staleAt).TotalMilliseconds;
            if (playing && elapsed > 0) _staleMs += elapsed * MediaTimeline.NormalizePlaybackRate(rate);
            _staleAt = now;
            var pos = (long)Math.Round(_staleMs);
            return durationMs > 0 ? Math.Min(pos, durationMs) : pos;
        }
    }
}
