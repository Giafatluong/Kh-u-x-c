using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    /// <summary>Tài riêng của các địch thêm ngày 31/12/2026, và sát thương cộng thêm theo chặng.</summary>
    public class NewEnemyTests
    {
        static ZombieBuild Build(PartDef head, PartDef torso, PartDef arm, params PartDef[] extra)
        {
            var build = new ZombieBuild(head, torso, arm);
            foreach (var part in extra) build.Sew(build.BestSlotFor(part).Value, part);
            return build;
        }

        static ZombieBuild Bait() => Build(PartCatalog.HeadNormal, PartCatalog.TorsoThin, PartCatalog.ArmClaw);
        static ZombieBuild Gunner() => Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun);

        /// <summary>16 máu, chỉ ra đòn đúng một lần khi vào trận.</summary>
        static ZombieBuild Wall() => Build(PartCatalog.HeadDog, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.GeneGiant);

        /// <summary>Địch được cộng máu để kịp ra đòn.</summary>
        static BattleReport Long(ZombieBuild[] squad, params EnemyDef[] enemies) => Battle.Run(squad, enemies, 1, new BattleOptions { EnemyBonusHp = 20 });

        static IEnumerable<BattleEvent> HitsBy(BattleReport report, EnemyDef enemy) =>
            report.Events.Where(e => e.Type == BattleEventType.Hit && e.Actor?.Enemy == enemy);

        static IEnumerable<BattleEvent> HitsByPlayer(BattleReport report) =>
            report.Events.Where(e => e.Type == BattleEventType.Hit && e.Actor?.Side == Side.Player);

        [Test]
        public void Shield_TakesTheHitForTheOneBehind()
        {
            var report = Battle.Run(new[] { Gunner() }, new[] { EnemyCatalog.Shield, null, null, EnemyCatalog.Hunter }, 1);
            Assert.AreSame(EnemyCatalog.Shield, HitsByPlayer(report).First().Target.Enemy);
        }

        [Test]
        public void Butcher_ChopsTheHealthiest_SniperShootsTheWeakest()
        {
            var squad = new[] { Bait(), Wall(), Bait() };
            Assert.AreEqual(1, HitsBy(Long(squad, EnemyCatalog.Butcher), EnemyCatalog.Butcher).First().Target.StartSlot);
            var weakest = HitsBy(Long(new[] { Wall(), Bait() }, EnemyCatalog.Sniper), EnemyCatalog.Sniper).First();
            Assert.AreEqual(1, weakest.Target.StartSlot);
        }

        [Test]
        public void Cleaner_HitsTheWholeBackRow()
        {
            var report = Long(new[] { Wall(), null, null, Wall(), Wall(), null }, EnemyCatalog.Cleaner);
            var hits = HitsBy(report, EnemyCatalog.Cleaner).ToList();
            CollectionAssert.AreEqual(new[] { 3, 4 }, hits.Where(h => h.Group == hits[0].Group).Select(h => h.Target.StartSlot));
        }

        [Test]
        public void Officer_StrengthensOthers_NotItself_AndNotTwice()
        {
            var report = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Police, EnemyCatalog.Officer }, 1);
            Assert.AreEqual(3, HitsBy(report, EnemyCatalog.Police).First().Amount);
            Assert.AreEqual(1, HitsBy(report, EnemyCatalog.Officer).First().Amount);
            var two = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Police, EnemyCatalog.Officer, EnemyCatalog.Officer }, 1);
            Assert.AreEqual(3, HitsBy(two, EnemyCatalog.Police).First().Amount);
        }

        [Test]
        public void Bloater_BurstsOnTheFrontRow_WhenItDies()
        {
            var report = Battle.Run(new[] { Wall(), Gunner(), null, Gunner() }, new[] { EnemyCatalog.Bloater }, 1);
            int burst = report.Events.FindIndex(e => e.Type == BattleEventType.Burst);
            Assert.Greater(burst, 0);
            var hits = report.Events.Skip(burst + 1).TakeWhile(e => e.Type == BattleEventType.Hit).ToList();
            CollectionAssert.AreEqual(new[] { 0, 1 }, hits.Select(h => h.Target.StartSlot));
            Assert.IsTrue(hits.All(h => h.Amount == 3));
            Assert.IsTrue(report.Won);
        }

        [Test]
        public void Bloater_KillingTheLastZombieIsALoss()
        {
            // Mồi 2 máu cào chết Xác phình còn 2 máu, vụ nổ giết luôn con mồi.
            var weak = new EnemyDef("Xác phình", 2, EnemyCatalog.Bloater.Strikes) { Mutated = true, DeathBlast = 3 };
            Assert.IsFalse(Battle.Run(new[] { Bait() }, new[] { weak }, 1).Won);
        }

        [Test]
        public void Spitter_WearsOneDurabilityPerHit()
        {
            var report = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Spitter }, 1);
            int hits = HitsBy(report, EnemyCatalog.Spitter).Count();
            int worn = report.Fighters.First(f => f.Side == Side.Player).Worn.Sum();
            Assert.Greater(worn, 0);
            Assert.LessOrEqual(worn, hits);
        }

        [Test]
        public void Twins_ActTwice_Regrower_Heals()
        {
            var twins = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Twins }, 1);
            Assert.AreEqual(2, HitsBy(twins, EnemyCatalog.Twins).Count(e => e.Round == 1));
            var heal = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Regrower }, 1).Events.First(e => e.Type == BattleEventType.Heal);
            Assert.AreSame(EnemyCatalog.Regrower, heal.Target.Enemy);
            Assert.AreEqual(2, heal.Amount, "mới mất 2 máu thì chỉ hồi 2");
        }

        [Test]
        public void Brood_SpawnsLarvaeWithoutBonusHp()
        {
            var report = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Brood }, 1, new BattleOptions { EnemyBonusHp = 14 });
            var summon = report.Events.First(e => e.Type == BattleEventType.Summon);
            Assert.AreEqual(2, summon.Round);
            Assert.AreSame(EnemyCatalog.Larva, summon.Target.Enemy);
            Assert.AreEqual(3, summon.Target.MaxHp);
        }

        [Test]
        public void Crawler_DodgesTheFirstHitOnly()
        {
            var report = Battle.Run(new[] { Gunner() }, new[] { EnemyCatalog.Crawler }, 1);
            Assert.AreEqual(1, report.Events.Count(e => e.Type == BattleEventType.Dodge));
            Assert.IsTrue(HitsByPlayer(report).Any());
        }

        [Test]
        public void StageThree_EnemiesHitHarder_AndTheCardSaysSo()
        {
            var report = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Police }, 1, new BattleOptions { EnemyBonusDamage = 1 });
            Assert.AreEqual(3, HitsBy(report, EnemyCatalog.Police).First().Amount);
            StringAssert.StartsWith("Gây 3 sát thương", EnemyCatalog.Police.CardText(1));
            Assert.AreEqual(EnemyCatalog.Nurse.CardText(), EnemyCatalog.Nurse.CardText(1), "đòn hồi máu không mạnh thêm");
            Assert.AreEqual(0, RunRules.BonusDamageAt(8));
            Assert.AreEqual(1, RunRules.BonusDamageAt(9));
        }

        [Test]
        public void MutantsInOneFightAreDifferent_AndCanBeSaved()
        {
            for (int seed = 0; seed < 40; seed++)
                foreach (var path in Encounter.Paths(9, 3, new List<string>(), new System.Random(seed)))
                {
                    var mutants = path.Slots.Where(e => e != null && e.IsMutant).ToList();
                    CollectionAssert.AllItemsAreUnique(mutants);
                    var loaded = Encounter.Load(path.Save());
                    CollectionAssert.AreEqual(path.Slots, loaded.Slots);
                    Assert.AreEqual(1, loaded.BonusDamage);
                }
        }

        [Test]
        public void EveryMutantTellsWhatItDoes()
        {
            foreach (var mutant in EnemyCatalog.Mutants) Assert.IsTrue(mutant.Breaks != null || mutant.Trait != "", mutant.Name);
        }
    }
}