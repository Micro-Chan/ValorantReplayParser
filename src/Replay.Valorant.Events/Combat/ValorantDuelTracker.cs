using Replay.Valorant.Combat;

namespace Replay.Valorant.Events.Combat;

/// <summary>
/// Groups hits between two agents into <see cref="ValorantDuel"/>s. A duel stays open while hits between the pair
/// (either direction) come no more than <see cref="ValorantDuel.GapSeconds"/> apart; a death of either or the round
/// ending closes it.
/// </summary>
internal sealed class ValorantDuelTracker(Func<uint, ValorantVitals> currentVitals)
{
    private readonly Dictionary<(uint, uint), Open> _open = [];

    /// <summary>True while any duel is open.</summary>
    public bool HasOpen => _open.Count > 0;

    /// <summary>Closes duels whose last hit is more than the gap before <paramref name="now"/>.</summary>
    public IReadOnlyList<ValorantDuel> Expire(float now, int packetId) =>
        Close(open => now - open.LastSeconds > ValorantDuel.GapSeconds, packetId, null);

    /// <summary>Closes every open duel (round over, replay over).</summary>
    public IReadOnlyList<ValorantDuel> CloseAll(int packetId) => Close(_ => true, packetId, null);

    /// <summary>
    /// Adds a hit by one agent on another; the victim's vitals come from the hit (<see cref="ValorantDamageDealt.VictimBefore"/>
    /// and <see cref="ValorantDamageDealt.VictimAfter"/>).
    /// </summary>
    public void OnHit(ValorantDamageDealt hit, ValorantActorRef attacker, ValorantActorRef victim)
    {
        var a = attacker.ActorNetGuid;
        var v = victim.ActorNetGuid;
        var key = a < v ? (a, v) : (v, a);
        if (!_open.TryGetValue(key, out var open))
        {
            open = new Open(hit.TimeSeconds,
                new Side(attacker, currentVitals(a)),
                new Side(victim, hit.VictimBefore ?? currentVitals(v)));
            _open[key] = open;
        }

        open.LastSeconds = hit.TimeSeconds;
        var dealer = open.Opener.Player.ActorNetGuid == a ? open.Opener : open.Other;
        var target = ReferenceEquals(dealer, open.Opener) ? open.Other : open.Opener;
        dealer.End = currentVitals(a);
        target.End = hit.VictimAfter ?? currentVitals(v);
        dealer.Hits++;
        dealer.Damage += hit.DamageTaken;
        if (hit.Region == EAresRegionalDamage.RegionalDamage_Headshot)
        {
            dealer.Headshots++;
        }

        if (hit.Source?.Label is { } label && !dealer.Sources.Contains(label))
        {
            dealer.Sources.Add(label);
        }
    }

    /// <summary>Closes the duels of an agent who died; the one with the killer carries the kill.</summary>
    public IReadOnlyList<ValorantDuel> OnDeath(uint victim, ValorantKill? kill, int packetId) =>
        Close(open => open.Opener.Player.ActorNetGuid == victim || open.Other.Player.ActorNetGuid == victim, packetId, (victim, kill));

    private List<ValorantDuel> Close(Func<Open, bool> predicate, int packetId, (uint Victim, ValorantKill? Kill)? death)
    {
        var closed = new List<ValorantDuel>();
        foreach (var (key, open) in _open.Where(entry => predicate(entry.Value)).ToList())
        {
            _open.Remove(key);
            var killer = death?.Kill?.Killer?.PlayerCharacterNetGuid;
            var byOther = killer is { } k && (k == open.Opener.Player.ActorNetGuid || k == open.Other.Player.ActorNetGuid);
            closed.Add(new ValorantDuel(
                death?.Kill?.TimeSeconds ?? open.LastSeconds,
                packetId,
                open.StartSeconds,
                Finish(open.Opener, death?.Victim),
                Finish(open.Other, death?.Victim),
                byOther ? death?.Kill : null));
        }

        return closed;
    }

    private ValorantDuelSide Finish(Side side, uint? died)
    {
        var dead = side.Player.ActorNetGuid == died;
        var end = side.End;
        return new ValorantDuelSide(side.Player, side.Hits, side.Headshots, side.Damage, side.Sources, side.Start,
            dead ? end with { Health = 0, TempHealth = 0 } : end, dead);
    }

    private sealed class Open(float startSeconds, Side opener, Side other)
    {
        public float StartSeconds { get; } = startSeconds;

        public float LastSeconds { get; set; } = startSeconds;

        public Side Opener { get; } = opener;

        public Side Other { get; } = other;
    }

    private sealed class Side(ValorantActorRef player, ValorantVitals start)
    {
        public ValorantActorRef Player { get; } = player;

        public ValorantVitals Start { get; } = start;

        /// <summary>Vitals after the duel's latest hit; later damage from others is not part of it.</summary>
        public ValorantVitals End { get; set; } = start;

        public int Hits { get; set; }

        public int Headshots { get; set; }

        public float Damage { get; set; }

        public List<string> Sources { get; } = [];
    }
}
