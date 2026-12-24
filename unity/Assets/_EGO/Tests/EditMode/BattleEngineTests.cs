using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using EGO.Battle;

namespace EGO.Tests
{
    public class BattleEngineTests
    {
        private static List<HeroSetup> TeamSet(int hp = 100, int attack = 15, int defense = 5, int speed = 10)
        {
            var list = new List<HeroSetup>();
            foreach (Team team in new[] { Team.Ally, Team.Enemy })
                for (int i = 0; i < 6; i++)
                    list.Add(new HeroSetup { Id = team + "_" + i, Team = team, Position = i,
                        MaxHp = hp, Attack = attack, Defense = defense, Speed = speed });
            return list;
        }

        [Test]
        public void SameSeedProducesIdenticalLog()
        {
            var engine = new BattleEngine();
            var setups = TeamSet();
            var a = engine.Run(setups, 123);
            var b = engine.Run(setups, 123);
            CollectionAssert.AreEqual(a.Events.Select(e => e.ToString()).ToArray(), b.Events.Select(e => e.ToString()).ToArray());
            Assert.AreEqual(a.Outcome, b.Outcome);
            CollectionAssert.AreEqual(a.Heroes.Select(h => h.Hp).ToArray(), b.Heroes.Select(h => h.Hp).ToArray());
        }

        [Test]
        public void EqualSpeedPriorityStaysFixedAcrossRounds()
        {
            var setups = TeamSet(hp: 100000);
            var result = new BattleEngine().Run(setups, 12345);
            var orders = result.Events.Where(e => e.Type == BattleEventType.Attack)
                .GroupBy(e => e.Round).Select(round => round.Select(e => e.ActorId).ToArray()).ToArray();

            Assert.AreEqual(BattleEngine.MaxRounds, orders.Length);
            Assert.AreEqual(setups.Count, orders[0].Length);
            foreach (var order in orders.Skip(1))
                CollectionAssert.AreEqual(orders[0], order);
        }

        [Test]
        public void EqualSpeedPriorityDependsOnSeedAndNotInputOrder()
        {
            var setups = TeamSet(hp: 100000);
            var engine = new BattleEngine();
            var first = FirstRoundOrder(engine.Run(setups, 12345));
            var reordered = FirstRoundOrder(engine.Run(setups.AsEnumerable().Reverse(), 12345));
            var otherSeed = FirstRoundOrder(engine.Run(setups, 54321));

            CollectionAssert.AreEqual(first, reordered);
            CollectionAssert.AreNotEqual(first, otherSeed);
        }

        private static string[] FirstRoundOrder(BattleResult result)
        {
            return result.Events.Where(e => e.Round == 1 && e.Type == BattleEventType.Attack)
                .Select(e => e.ActorId).ToArray();
        }

        [Test]
        public void BattleStopsWithinTenRounds()
        {
            var result = new BattleEngine().Run(TeamSet(100000), 1);
            Assert.AreEqual(10, result.RoundsPlayed);
            Assert.AreEqual(BattleOutcome.Draw, result.Outcome);
        }

        [TestCase(Team.Ally, BattleOutcome.AllyWin)]
        [TestCase(Team.Enemy, BattleOutcome.EnemyWin)]
        public void TimeoutFavorsHpRatioOverRawHp(Team higherRatio, BattleOutcome expected)
        {
            var result = RunTimeoutWithUnequalMaxHp(higherRatio, attack: 40);
            var better = result.Heroes.Where(h => h.Team == higherRatio).ToArray();
            var other = result.Heroes.Where(h => h.Team != higherRatio).ToArray();

            Assert.AreEqual(BattleEngine.MaxRounds, result.RoundsPlayed);
            Assert.AreEqual(BattleEngine.TeamSize, better.Count(h => h.IsAlive));
            Assert.AreEqual(BattleEngine.TeamSize, other.Count(h => h.IsAlive));
            Assert.Less(better.Sum(h => h.Hp), other.Sum(h => h.Hp));
            Assert.AreEqual(expected, result.Outcome);
        }

        [Test]
        public void TimeoutDrawsAtEqualRatiosWithDifferentMaxHp()
        {
            var result = RunTimeoutWithUnequalMaxHp(Team.Ally, attack: 20);
            int allyHp = result.Heroes.Where(h => h.Team == Team.Ally).Sum(h => h.Hp);
            int enemyHp = result.Heroes.Where(h => h.Team == Team.Enemy).Sum(h => h.Hp);

            Assert.AreEqual(BattleEngine.MaxRounds, result.RoundsPlayed);
            Assert.IsTrue(result.Heroes.All(h => h.IsAlive));
            Assert.AreEqual(59400, allyHp);
            Assert.AreEqual(118800, enemyHp);
            Assert.AreEqual(BattleOutcome.Draw, result.Outcome);
        }

        private static BattleResult RunTimeoutWithUnequalMaxHp(Team smallerTeam, int attack)
        {
            var setups = TeamSet(hp: 20000, attack: 10, defense: 0);
            foreach (var hero in setups.Where(h => h.Team == smallerTeam))
            {
                hero.MaxHp = 10000;
                hero.Attack = attack;
            }
            return new BattleEngine().Run(setups, 12345);
        }

        [Test]
        public void EachActorActsAtMostOncePerRound()
        {
            var result = new BattleEngine().Run(TeamSet(), 7);
            Assert.IsTrue(result.Events.Where(e => e.Type == BattleEventType.Attack)
                .GroupBy(e => new { e.Round, e.ActorId }).All(g => g.Count() == 1));
        }

        [Test]
        public void SpeedDeterminesFirstActor()
        {
            var setups = TeamSet();
            setups.Single(x => x.Id == "Enemy_5").Speed = 999;
            var result = new BattleEngine().Run(setups, 3);
            Assert.AreEqual("Enemy_5", result.Events.First(e => e.Type == BattleEventType.Attack).ActorId);
        }

        [Test]
        public void InvalidTeamIsRejected()
        {
            var setups = TeamSet();
            setups.RemoveAt(0);
            Assert.Throws<ArgumentException>(() => new BattleEngine().Run(setups, 1));
        }

        [Test]
        public void DeadHeroCannotAct()
        {
            var setups = TeamSet(hp: 1, attack: 100);
            var result = new BattleEngine().Run(setups, 4);
            var deaths = result.Events.Where(e => e.Type == BattleEventType.Defeated).ToList();
            foreach (var death in deaths)
                Assert.IsFalse(result.Events.Any(e => e.Type == BattleEventType.Attack &&
                    e.ActorId == death.TargetId && e.Round > death.Round));
        }

        [Test]
        public void DamageIsPositiveAndDefenseReducesIt()
        {
            Assert.GreaterOrEqual(DamageCalculator.Calculate(10, 0), 1);
            Assert.Greater(DamageCalculator.Calculate(100, 0), DamageCalculator.Calculate(100, 100));
        }
    }
}
