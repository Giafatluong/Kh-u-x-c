using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    public class AbilityTests
    {
        static ZombieBuild Zombie(PartDef head, PartDef torso, PartDef arm) => new ZombieBuild(head, torso, arm);
        static ZombieBuild Bait() => Zombie(PartCatalog.HeadNormal, PartCatalog.TorsoThin, PartCatalog.ArmClaw);

        static EnemyDef Foe(int hp, int damage) => new EnemyDef("Địch", hp, new Strike(StrikeTarget.FrontOne, damage));

        static BattleReport Fight(AbilityDef ability, ZombieBuild[] squad, params EnemyDef[] enemies) =>
            Battle.Run(squad, enemies, 1, new AbilitySet(ability));

        static List<int> PlayerHits(BattleReport report) =>
            report.Events.Where(e => e.Type == BattleEventType.Hit && e.Actor.Side == Side.Player).Select(e => e.Amount).ToList();

        [Test]
        public void ToxicGas_OnlyBoostsRowStrikes()
        {
            var bomber = Zombie(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmBomb);
            Assert.AreEqual(3, PlayerHits(Fight(AbilityCatalog.ToxicGas, new[] { bomber }, Foe(20, 1)))[0]);
            Assert.AreEqual(2, PlayerHits(Fight(AbilityCatalog.ToxicGas, new[] { Bait() }, Foe(20, 1)))[0]);
        }

        [Test]
        public void DirtyClaws_BoostsEveryClawHit_ButNotGuns()
        {
            var talon = Zombie(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmTalon);
            var gun = Zombie(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun);
            CollectionAssert.AreEqual(new[] { 2, 2 }, PlayerHits(Fight(AbilityCatalog.DirtyClaws, new[] { talon }, Foe(20, 1))).Take(2));
            Assert.AreEqual(3, PlayerHits(Fight(AbilityCatalog.DirtyClaws, new[] { gun }, Foe(20, 1)))[0]);
        }

        [Test]
        public void ThickSkin_AddsOneMaxHp()
        {
            Assert.AreEqual(3, Fight(AbilityCatalog.ThickSkin, new[] { Bait() }, Foe(20, 1)).Fighters[0].MaxHp);
        }

        [Test]
        public void Funeral_HealsTheWeakestHurtAlly()
        {
            // Lính phun lửa làm cả ba con mất 2 máu: con gầy chết, con béo còn 6 được hồi 2.
            var fat = Zombie(PartCatalog.HeadDog, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            var report = Fight(AbilityCatalog.Funeral, new[] { Bait(), fat }, new EnemyDef("Lửa", 50, new Strike(StrikeTarget.FrontRow, 2)));
            var heal = report.Events.First(e => e.Type == BattleEventType.Heal);
            Assert.AreEqual("Chó cào", heal.Target.Name);
            Assert.AreEqual(8, heal.HpAfter);
        }

        [Test]
        public void Fuse_CanKillTheLastEnemy()
        {
            // Mồi cào 2 còn 1 máu, địch đánh chết mồi, ngòi nổ gây nốt 1. Còn Chó sống nên thắng.
            var dog = Zombie(PartCatalog.HeadNurse, PartCatalog.TorsoNormal, PartCatalog.ArmSyringe);
            var report = Fight(AbilityCatalog.Fuse, new[] { Bait(), null, null, dog }, Foe(3, 2));
            Assert.IsTrue(report.Won);
            Assert.AreEqual(1, report.Rounds);
        }

        [Test]
        public void RiseAgain_RevivesOnlyTheFirstDeath_AndStillCountsAsADeath()
        {
            var nurse = Zombie(PartCatalog.HeadNurse, PartCatalog.TorsoNormal, PartCatalog.ArmBomb);
            var report = Fight(AbilityCatalog.RiseAgain, new[] { Bait(), null, null, nurse }, Foe(50, 2));
            Assert.AreEqual(1, report.Events.Count(e => e.Type == BattleEventType.Revive));
            Assert.AreEqual(2, report.Events.Count(e => e.Type == BattleEventType.Death && e.Target.Name == "Zombie cào"));
            Assert.AreEqual(2, report.Fighters.Single(f => f.Name == "Y tá bom").Activations);
        }

        [Test]
        public void RiseAgain_SavesTheLastZombieFromAnInstantLoss()
        {
            // Con duy nhất chết ở vòng 1, sống lại với 1 máu rồi cào chết địch ở vòng 2.
            Assert.IsTrue(Fight(AbilityCatalog.RiseAgain, new[] { Bait() }, Foe(4, 2)).Won);
        }

        [Test]
        public void Sentence_ShowsBoostedDamage()
        {
            StringAssert.Contains("gây 3 sát thương", Bait().SentenceWith(new AbilitySet(AbilityCatalog.DirtyClaws)));
            StringAssert.Contains("gây 2 sát thương", Bait().Sentence);
        }
    }
}
