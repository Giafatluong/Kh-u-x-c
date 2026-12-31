using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    public class BattleTests
    {
        static ZombieBuild Bait() => new ZombieBuild(PartCatalog.HeadNormal, PartCatalog.TorsoThin, PartCatalog.ArmClaw);
        static ZombieBuild Basic() => new ZombieBuild(PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmClaw);
        static ZombieBuild BombNurse() => new ZombieBuild(PartCatalog.HeadNurse, PartCatalog.TorsoNormal, PartCatalog.ArmBomb);

        static ZombieBuild With(ZombieBuild build, SewSlot slot, PartDef part)
        {
            build.Sew(slot, part);
            return build;
        }

        static BattleReport Fight(ZombieBuild[] squad, params EnemyDef[] enemies) => Battle.Run(squad, enemies, 1);

        static EnemyDef Dummy(int hp) => new EnemyDef("Bao cát", hp, new Strike(StrikeTarget.FrontOne, 1));

        [Test]
        public void GddExample_TwoBaitsAndBombNurse_BeatThreePolice()
        {
            var report = Fight(new[] { Bait(), Bait(), null, BombNurse() },
                EnemyCatalog.Police, EnemyCatalog.Police, EnemyCatalog.Police);

            Assert.IsTrue(report.Won);
            Assert.AreEqual(1, report.Rounds);
            Assert.AreEqual(2, report.Fighters.Single(f => f.Name == "Y tá bom").Activations);

            // Đúng 6 bước trong bảng ví dụ ở mục 3 của GDD.
            var steps = report.Events.Where(e => e.Type == BattleEventType.Activate).Select(e => $"{e.Actor.Name}{e.Actor.Slot}");
            CollectionAssert.AreEqual(new[] { "Zombie cào0", "Cảnh sát0", "Y tá bom3", "Zombie cào1", "Cảnh sát2", "Y tá bom3" }, steps);
        }

        [Test]
        public void GddExample_OneBait_Loses()
        {
            var report = Fight(new[] { Bait(), null, null, BombNurse() },
                EnemyCatalog.Police, EnemyCatalog.Police, EnemyCatalog.Police);
            Assert.IsFalse(report.Won);
        }

        [Test]
        public void GddExample_TwoHeadedDogNurse_ClearsThreePoliceOnFirstBaitDeath()
        {
            var twoHeads = new ZombieBuild(PartCatalog.HeadDog, PartCatalog.TorsoFat, PartCatalog.ArmBomb);
            twoHeads.Sew(SewSlot.Gene1, PartCatalog.GeneTwoHeads);
            twoHeads.Sew(SewSlot.Head2, PartCatalog.HeadNurse);
            var report = Fight(new[] { Bait(), null, null, twoHeads },
                EnemyCatalog.Police, EnemyCatalog.Police, EnemyCatalog.Police);
            Assert.IsTrue(report.Won);
            Assert.AreEqual(1, report.Rounds);
        }

        [Test]
        public void DogHead_StrikesOnceAtStart_ThenNeverOnTurn()
        {
            var dog = new ZombieBuild(PartCatalog.HeadDog, PartCatalog.TorsoNormal, PartCatalog.ArmClaw);
            var report = Fight(new[] { dog }, Dummy(50));
            Assert.AreEqual(1, report.Fighters[0].Activations);
            Assert.AreEqual(0, report.Events.First(e => e.Type == BattleEventType.Activate).Round);
        }

        [Test]
        public void SoldierHead_StrikesTwiceOnFirstTurnOnly()
        {
            var soldier = new ZombieBuild(PartCatalog.HeadSoldier, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            var report = Fight(new[] { soldier }, Dummy(8));
            Assert.AreEqual(2, report.Events.Count(e => e.Type == BattleEventType.Activate && e.Round == 1 && e.Actor.Side == Side.Player));
            Assert.AreEqual(1, report.Events.Count(e => e.Type == BattleEventType.Activate && e.Round == 2 && e.Actor.Side == Side.Player));
        }

        [Test]
        public void CrushedHead_StrikesWhenHit_ButNotOnTurn()
        {
            var crushed = new ZombieBuild(PartCatalog.HeadCrushed, PartCatalog.TorsoMedic, PartCatalog.ArmClaw);
            var report = Fight(new[] { crushed }, Dummy(4));
            Assert.IsTrue(report.Won);
            Assert.AreEqual(2, report.Fighters[0].Activations);
        }

        [Test]
        public void PoliceTorso_ReducesDamage_ToMinimumOne()
        {
            var tank = new ZombieBuild(PartCatalog.HeadDog, PartCatalog.TorsoPolice, PartCatalog.ArmClaw);
            Assert.AreEqual(1, FirstHit(tank, 2));
            Assert.AreEqual(1, FirstHit(tank, 1));
        }

        static int FirstHit(ZombieBuild build, int damage) =>
            Fight(new[] { build }, new EnemyDef("Địch", 50, new Strike(StrikeTarget.FrontOne, damage)))
                .Events.First(e => e.Type == BattleEventType.Hit && e.Actor.Side == Side.Enemy).Amount;

        [Test]
        public void SpiderLegs_DodgeOnlyTheFirstHit()
        {
            var report = Fight(new[] { With(Basic(), SewSlot.Leg, PartCatalog.LegSpider) }, Dummy(20));
            Assert.AreEqual(1, report.Events.Count(e => e.Type == BattleEventType.Dodge));
            Assert.IsTrue(report.Events.Any(e => e.Type == BattleEventType.Hit && e.Actor.Side == Side.Enemy));
        }

        [Test]
        public void Legs_ChangeTurnOrder()
        {
            var report = Fight(new[]
            {
                With(Basic(), SewSlot.Leg, PartCatalog.LegPillar),
                Basic(),
                With(Basic(), SewSlot.Leg, PartCatalog.LegDog)
            }, Dummy(50));
            var order = report.Events.Where(e => e.Type == BattleEventType.Activate && e.Round == 1)
                .Select(e => e.Actor.Side == Side.Enemy ? -1 : e.Actor.Slot);
            CollectionAssert.AreEqual(new[] { 2, 1, -1, 0 }, order);
        }

        [Test]
        public void Gun_HitsBackRow_ThenFrontWhenBackIsEmpty()
        {
            var gunner = new ZombieBuild(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun);
            var report = Fight(new[] { gunner }, Dummy(3), null, null, Dummy(3));
            var slots = report.Events.Where(e => e.Type == BattleEventType.Hit && e.Actor.Side == Side.Player).Select(e => e.Target.Slot);
            CollectionAssert.AreEqual(new[] { 3, 0 }, slots);
        }

        [Test]
        public void ActivationCap_StopsAtFivePerRound()
        {
            var crushed = new ZombieBuild(PartCatalog.HeadCrushed, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            crushed.Sew(SewSlot.Gene1, PartCatalog.GeneGiant);
            var many = new EnemyDef("Súng máy", 99, new Strike(StrikeTarget.FrontOne, 1, 8));
            var report = Fight(new[] { crushed }, many);
            Assert.AreEqual(5, report.Events.Count(e => e.Type == BattleEventType.Activate && e.Round == 1 && e.Actor.Side == Side.Player));
        }

        [Test]
        public void Stalemate_EndsByFatigue_AndBothDeadIsALoss()
        {
            // Hai bên chỉ biết hồi máu nên không ai đánh được ai.
            var healer = new ZombieBuild(PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmSyringe);
            var report = Fight(new[] { healer }, new EnemyDef("Y tá", 4, new Strike(StrikeTarget.WeakestAlly, 2)));
            Assert.IsFalse(report.Won);
            // Mất 1 ở vòng 11, 2 ở vòng 12, 1 còn lại ở vòng 13.
            Assert.AreEqual(13, report.Rounds);
        }

        [Test]
        public void MaxHp_AppliesGenes()
        {
            var fat = new ZombieBuild(PartCatalog.HeadNurse, PartCatalog.TorsoFat, PartCatalog.ArmBomb);
            fat.Sew(SewSlot.Gene1, PartCatalog.GeneExtraArm);
            Assert.AreEqual(6, fat.MaxHp);
            fat.Sew(SewSlot.Gene2, PartCatalog.GeneGiant);
            Assert.AreEqual(14, fat.MaxHp);
            var thin = With(Bait(), SewSlot.Gene1, PartCatalog.GeneExtraArm);
            Assert.AreEqual(1, thin.MaxHp);
        }

        [Test]
        public void Sewing_OnlyAcceptsMatchingOpenSlots()
        {
            var build = Basic();
            Assert.IsFalse(build.CanSew(SewSlot.Head, PartCatalog.ArmBomb));
            Assert.IsFalse(build.CanSew(SewSlot.Head2, PartCatalog.HeadDog));
            build.Sew(SewSlot.Gene1, PartCatalog.GeneTwoHeads);
            Assert.IsTrue(build.CanSew(SewSlot.Head2, PartCatalog.HeadDog));
            Assert.IsFalse(build.CanSew(SewSlot.Gene2, PartCatalog.GeneTwoHeads));
        }

        [Test]
        public void RemovingGene_AlsoReturnsTheGrownPart()
        {
            var build = With(Basic(), SewSlot.Gene1, PartCatalog.GeneExtraArm);
            build.Sew(SewSlot.Arm2, PartCatalog.ArmBomb);
            CollectionAssert.AreEquivalent(new[] { PartCatalog.GeneExtraArm, PartCatalog.ArmBomb }, build.Unsew(SewSlot.Gene1).Select(p => p.Part));
            Assert.IsNull(build[SewSlot.Arm2]);
        }

        [Test]
        public void Sentence_ReadsLikeTheGdd()
        {
            Assert.AreEqual("Khi đồng đội chết, gây 2 sát thương lên cả hàng trước.", BombNurse().Sentence);
        }

        [Test]
        public void SameSeed_SameBattle()
        {
            var a = new[] { With(Basic(), SewSlot.Gene1, PartCatalog.GeneTwoHeads), BombNurse() };
            var slots = Encounter.ForBoss(EnemyCatalog.Releaser, 2, new System.Random(1)).Slots;
            var first = Battle.Run(a, slots, 42);
            var second = Battle.Run(a, slots, 42);
            Assert.AreEqual(first.Events.Count, second.Events.Count);
            Assert.AreEqual(first.Won, second.Won);
        }

        [Test]
        public void PoliceChief_SummonsEveryTwoRounds_IntoFreeSlots()
        {
            var wall = new ZombieBuild(PartCatalog.HeadDog, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            wall.Sew(SewSlot.Gene1, PartCatalog.GeneGiant);
            var report = Fight(new[] { wall, wall.Clone(), wall.Clone() }, EnemyCatalog.PoliceChief);
            var summons = report.Events.Where(e => e.Type == BattleEventType.Summon).ToList();
            CollectionAssert.AreEqual(new[] { 2, 4 }, summons.Take(2).Select(e => e.Round));
            CollectionAssert.AreEqual(new[] { 1, 2 }, summons.Take(2).Select(e => e.Target.Slot));
            Assert.IsTrue(summons[0].Target.Activations > 0);
        }
    }
}
