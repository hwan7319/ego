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
        }

        [Test]
        public void BattleStopsWithinTenRounds()
        {
            var result = new BattleEngine().Run(TeamSet(100000), 1);
            Assert.AreEqual(10, result.RoundsPlayed);
            Assert.AreEqual(BattleOutcome.Draw, result.Outcome);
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
