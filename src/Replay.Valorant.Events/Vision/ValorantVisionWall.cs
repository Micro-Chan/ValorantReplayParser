using Replay.Valorant.Vision;

namespace Replay.Valorant.Events.Vision;

/// <summary>
/// One sight-blocking wall (one cast) built from its events: segments, switches and removal. Says when it stands: a
/// timed wall (Blaze, High Tide) from its first segment until <see cref="ValorantWallInfo.DurationSeconds"/> after its
/// latest one; a toggled wall (Toxic Screen) from <see cref="ValorantWallInfo.UpDelaySeconds"/> after each switch on
/// until <see cref="ValorantWallInfo.DownDelaySeconds"/> after the next switch off. Removal ends it.
/// </summary>
public sealed class ValorantVisionWall
{
    private readonly List<ValorantWallSegmentAdded> _segments = [];
    private readonly List<ValorantWallToggled> _toggles = [];

    /// <summary>Starts a wall from its first event's kind.</summary>
    /// <param name="info">Wall kind.</param>
    public ValorantVisionWall(ValorantWallInfo info) => Info = info;

    /// <summary>Wall kind.</summary>
    public ValorantWallInfo Info { get; }

    /// <summary>Segments in placement order.</summary>
    public IReadOnlyList<ValorantWallSegmentAdded> Segments => _segments;

    /// <summary>Switches on and off (toggled walls).</summary>
    public IReadOnlyList<ValorantWallToggled> Toggles => _toggles;

    /// <summary>When the manager closed, if it has.</summary>
    public float? RemovedAtSeconds { get; private set; }

    /// <summary>Adds a segment.</summary>
    /// <param name="segment">The segment.</param>
    public void Add(ValorantWallSegmentAdded segment) => _segments.Add(segment);

    /// <summary>Adds a switch.</summary>
    /// <param name="toggle">The switch.</param>
    public void Add(ValorantWallToggled toggle) => _toggles.Add(toggle);

    /// <summary>Marks the wall removed.</summary>
    /// <param name="timeSeconds">When the manager closed.</param>
    public void Remove(float timeSeconds) => RemovedAtSeconds ??= timeSeconds;

    /// <summary>Whether the wall blocks sight at <paramref name="timeSeconds"/>, from what was known by then.</summary>
    /// <param name="timeSeconds">Replay time.</param>
    public bool StandsAt(float timeSeconds) =>
        Standing(timeSeconds).Any(span => span.From <= timeSeconds && timeSeconds <= span.To);

    /// <summary>
    /// When the wall blocks sight, using events up to <paramref name="untilSeconds"/>; a wall still up then is cut there.
    /// </summary>
    /// <param name="untilSeconds">End of the known timeline (e.g. the round end or now).</param>
    public IReadOnlyList<(float From, float To)> Standing(float untilSeconds)
    {
        var end = Math.Min(untilSeconds, RemovedAtSeconds ?? float.MaxValue);
        var placed = _segments.Where(s => s.TimeSeconds <= end).ToList();
        if (placed.Count == 0)
        {
            return [];
        }

        var spans = new List<(float From, float To)>();
        if (!Info.Toggled)
        {
            var to = Math.Min(end, placed[^1].TimeSeconds + (float)(Info.DurationSeconds ?? 0));
            spans.Add((placed[0].TimeSeconds, to));
            return spans;
        }

        float? upAt = null;
        foreach (var toggle in _toggles.Where(t => t.TimeSeconds <= end))
        {
            if (toggle.Up && upAt is null)
            {
                upAt = toggle.TimeSeconds;
            }
            else if (!toggle.Up && upAt is { } up)
            {
                Add(spans, up + (float)Info.UpDelaySeconds, Math.Min(end, toggle.TimeSeconds + (float)Info.DownDelaySeconds));
                upAt = null;
            }
        }

        if (upAt is { } stillUp)
        {
            Add(spans, stillUp + (float)Info.UpDelaySeconds, end);
        }

        return spans;
    }

    private static void Add(List<(float From, float To)> spans, float from, float to)
    {
        if (to > from)
        {
            spans.Add((from, to));
        }
    }
}
