using System;
using System.Collections.Generic;
using System.Linq;

namespace EGO.Battle
{
    public enum Team { Ally, Enemy }
    public enum BattleOutcome { AllyWin, EnemyWin, Draw }
    public enum BattleEventType { RoundStarted, Attack, Damage, Defeated, BattleEnded }

    public sealed class HeroSetup
    {
        public string Id;
        public Team Team;
        public int Position;
        public int MaxHp;
        public int Attack;
        public int Defense;
        public int Speed;
    }

    public sealed class BattleHero
    {
        public readonly string Id;
        public readonly Team Team;
        public readonly int Position;
        public readonly int MaxHp;
        public readonly int Attack;
        public readonly int Defense;
        public readonly int Speed;
        public int Hp { get; internal set; }
        public bool IsAlive { get { return Hp > 0; } }

        internal BattleHero(HeroSetup setup)
        {
            Id = setup.Id;
            Team = setup.Team;
            Position = setup.Position;
            MaxHp = setup.MaxHp;
            Attack = setup.Attack;
            Defense = setup.Defense;
            Speed = setup.Speed;
            Hp = setup.MaxHp;
        }
    }

    public sealed class BattleEvent
    {
        public readonly int Round;
        public readonly BattleEventType Type;
        public readonly string ActorId;
        public readonly string TargetId;
        public readonly int Value;
        public BattleEvent(int round, BattleEventType type, string actorId = null, string targetId = null, int value = 0)
        {
            Round = round; Type = type; ActorId = actorId; TargetId = targetId; Value = value;
        }
        public override string ToString()
        {
            return "[R" + Round + "] " + Type + " " + (ActorId ?? "") + " -> " + (TargetId ?? "") + " " + Value;
        }
    }

    public sealed class BattleResult
    {
        public readonly BattleOutcome Outcome;
        public readonly int RoundsPlayed;
        public readonly IReadOnlyList<BattleEvent> Events;
        public readonly IReadOnlyList<BattleHero> Heroes;
        public BattleResult(BattleOutcome outcome, int roundsPlayed, List<BattleEvent> events, List<BattleHero> heroes)
        {
            Outcome = outcome; RoundsPlayed = roundsPlayed;
            Events = events.AsReadOnly(); Heroes = heroes.AsReadOnly();
        }
    }

    // Deterministic integer PRNG: avoids depending on System.Random implementation details.
    internal sealed class BattleRandom
    {
        private uint state;
        public BattleRandom(uint seed) { state = seed == 0 ? 0x9E3779B9u : seed; }
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0) throw new ArgumentOutOfRangeException("maxExclusive");
            state ^= state << 13; state ^= state >> 17; state ^= state << 5;
            return (int)(state % (uint)maxExclusive);
        }
    }

    public static class DamageCalculator
    {
        // Workshop 56 ratio defense: K=1000 is a provisional balance constant.
        public static int Calculate(int attack, int defense)
        {
            if (attack < 0 || defense < 0) throw new ArgumentOutOfRangeException();
            return Math.Max(1, (int)((long)attack * 1000L / (1000L + defense)));
        }
    }

    public sealed class BattleEngine
    {
        public const int TeamSize = 6;
        public const int MaxRounds = 10;

        public BattleResult Run(IEnumerable<HeroSetup> setups, uint seed)
        {
            if (setups == null) throw new ArgumentNullException("setups");
            var input = setups.ToList();
            Validate(input);
            var heroes = input.Select(x => new BattleHero(x)).ToList();
            long allyEntryMaxHp = heroes.Where(h => h.Team == Team.Ally).Sum(h => (long)h.MaxHp);
            long enemyEntryMaxHp = heroes.Where(h => h.Team == Team.Enemy).Sum(h => (long)h.MaxHp);
            var events = new List<BattleEvent>();
            var random = new BattleRandom(seed);
            var turnOrder = CreateTurnOrder(heroes, seed);

            for (int round = 1; round <= MaxRounds; round++)
            {
                events.Add(new BattleEvent(round, BattleEventType.RoundStarted));
                foreach (var actor in turnOrder)
                {
                    if (!actor.IsAlive) continue;
                    var targets = heroes.Where(h => h.Team != actor.Team && h.IsAlive)
                        .OrderBy(h => h.Position).ThenBy(h => h.Id, StringComparer.Ordinal).ToList();
                    if (targets.Count == 0) break;

                    // Phase 1 AI: select one living opponent using the battle seed.
                    var target = targets[random.Next(targets.Count)];
                    events.Add(new BattleEvent(round, BattleEventType.Attack, actor.Id, target.Id));
                    int damage = DamageCalculator.Calculate(actor.Attack, target.Defense);
                    target.Hp = Math.Max(0, target.Hp - damage);
                    events.Add(new BattleEvent(round, BattleEventType.Damage, actor.Id, target.Id, damage));
                    if (!target.IsAlive)
                        events.Add(new BattleEvent(round, BattleEventType.Defeated, actor.Id, target.Id));

                    if (!heroes.Any(h => h.Team != actor.Team && h.IsAlive))
                        return Finish(actor.Team == Team.Ally ? BattleOutcome.AllyWin : BattleOutcome.EnemyWin, round, events, heroes);
                }
            }

            // Timeout: compare living hero count, then remaining HP relative to entry max HP.
            int allyCount = heroes.Count(h => h.Team == Team.Ally && h.IsAlive);
            int enemyCount = heroes.Count(h => h.Team == Team.Enemy && h.IsAlive);
            long allyHp = heroes.Where(h => h.Team == Team.Ally).Sum(h => (long)h.Hp);
            long enemyHp = heroes.Where(h => h.Team == Team.Enemy).Sum(h => (long)h.Hp);
            // Cross-multiply exactly. Six int-sized HP values per side can exceed long when multiplied.
            int hpRatioOrder = ((decimal)allyHp * enemyEntryMaxHp)
                .CompareTo((decimal)enemyHp * allyEntryMaxHp);
            var outcome = allyCount != enemyCount
                ? (allyCount > enemyCount ? BattleOutcome.AllyWin : BattleOutcome.EnemyWin)
                : (hpRatioOrder > 0 ? BattleOutcome.AllyWin : hpRatioOrder < 0 ? BattleOutcome.EnemyWin : BattleOutcome.Draw);
            return Finish(outcome, MaxRounds, events, heroes);
        }

        private static BattleHero[] CreateTurnOrder(List<BattleHero> heroes, uint seed)
        {
            // Canonicalize the input before shuffling. Keep turn-order draws separate from targeting.
            var shuffled = heroes.OrderBy(hero => hero.Id, StringComparer.Ordinal).ToArray();
            var tieRandom = new BattleRandom(seed);
            for (int i = shuffled.Length - 1; i > 0; i--)
            {
                int j = tieRandom.Next(i + 1);
                var hero = shuffled[i];
                shuffled[i] = shuffled[j];
                shuffled[j] = hero;
            }

            // Stable sort preserves the seeded priority for equal speeds.
            return shuffled.OrderByDescending(hero => hero.Speed).ToArray();
        }

        private static BattleResult Finish(BattleOutcome outcome, int round, List<BattleEvent> events, List<BattleHero> heroes)
        {
            events.Add(new BattleEvent(round, BattleEventType.BattleEnded, value: (int)outcome));
            return new BattleResult(outcome, round, events, heroes);
        }

        private static void Validate(List<HeroSetup> setups)
        {
            if (setups.Count != TeamSize * 2 || setups.Count(x => x.Team == Team.Ally) != TeamSize ||
                setups.Count(x => x.Team == Team.Enemy) != TeamSize)
                throw new ArgumentException("Exactly six heroes per team are required.");
            if (setups.Any(x => x == null || string.IsNullOrWhiteSpace(x.Id) || x.MaxHp <= 0 ||
                x.Attack < 0 || x.Defense < 0 || x.Speed < 0 || x.Position < 0 || x.Position >= TeamSize))
                throw new ArgumentException("Invalid hero setup.");
            if (setups.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != setups.Count)
                throw new ArgumentException("Hero IDs must be unique.");
            foreach (Team team in new[] { Team.Ally, Team.Enemy })
                if (setups.Where(x => x.Team == team).Select(x => x.Position).Distinct().Count() != TeamSize)
                    throw new ArgumentException("Each team must use positions 0..5 exactly once.");
        }
    }
}
