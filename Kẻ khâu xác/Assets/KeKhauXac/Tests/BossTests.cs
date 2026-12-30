using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    /// <summary>Luật riêng của trùm, địch đột biến và trận cuối.</summary>
    public class BossTests
    {
        static ZombieBuild Build(PartDef head, PartDef torso, PartDef arm, params PartDef[] extra)
        {
            var build = new ZombieBuild(head, torso, arm);
            foreach (var part in extra) build.Sew(build.BestSlotFor(part).Value, part);
            return build;
        }

        static ZombieBuild Bait() => Build(PartCatalog.HeadNormal, PartCatalog.TorsoThin, PartCatalog.ArmClaw);

        /// <summary>16 máu, chỉ ra đòn đúng một lần khi vào trận.</summary>
        static ZombieBuild Wall(params PartDef[] extra) =>
            Build(PartCatalog.HeadDog, PartCatalog.TorsoFat, PartCatalog.ArmClaw, new[] { PartCatalog.GeneGiant }.Concat(extra).ToArray());

        static BattleReport Fight(ZombieBuild[] squad, params EnemyDef[] enemies) => Battle.Run(squad, enemies, 1);

        static IEnumerable<BattleEvent> Of(BattleReport report, BattleEventType type) => report.Events.Where(e => e.Type == type);

        static EnemyDef With(EnemyDef mutant, int hp) => new EnemyDef(mutant.Name, hp, mutant.Strikes) { Breaks = mutant.Breaks };

        [Test]
        public void MorgueDirector_HealsThreeWhenAZombieDies()
        {
            var report = Fight(new[] { Bait(), Bait(), Wall() }, EnemyCatalog.MorgueDirector);
            var heal = Of(report, BattleEventType.Heal).First();
            Assert.AreSame(EnemyCatalog.MorgueDirector, heal.Target.Enemy);
            // Chó cào 2, mồi 1 cào 2, trùm giết mồi 1 rồi hồi 3.
            Assert.AreEqual(3, heal.Amount);
            Assert.AreEqual(19, heal.HpAfter);
        }

        [Test]
        public void PackLeader_ActsTwice_AndBleeds()
        {
            var report = Fight(new[] { Wall() }, EnemyCatalog.PackLeader);
            Assert.AreEqual(2, Of(report, BattleEventType.Activate).Count(e => e.Round == 1));
            Assert.AreEqual(1, Of(report, BattleEventType.Fatigue).Count(e => e.Round == 1 && e.Target.Side == Side.Enemy));
        }

        [Test]
        public void ArmoredTruck_BlocksWeakStrikesCompletely()
        {
            var gunner = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun);
            var report = Fight(new[] { Wall(), gunner }, EnemyCatalog.ArmoredTruck);
            var hits = Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == Side.Player).ToList();
            Assert.AreEqual(0, hits[0].Amount, "cào 2 không xuyên giáp 2");
            Assert.AreEqual(1, hits[1].Amount, "súng 3 còn 1");
        }

        [Test]
        public void Releaser_DropsAMutantEveryThreeRounds()
        {
            var report = Fight(new[] { Wall(), Wall(), Wall() }, EnemyCatalog.Releaser);
            var summons = Of(report, BattleEventType.Summon).ToList();
            CollectionAssert.AreEqual(new[] { 3, 6 }, summons.Take(2).Select(e => e.Round));
            Assert.IsTrue(summons.All(e => e.Target.Enemy.IsMutant));
        }

        [Test]
        public void FailedSuperhuman_ChangesTargetEveryTenHpLost()
        {
            // Mỗi vòng mất 8 máu: 30, 22, 14, 6. Đổi sang hàng sau khi còn 20 trở xuống, con nhiều máu nhất khi còn 10 trở xuống.
            var hitter = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            var squad = new[] { hitter, hitter.Clone(), hitter.Clone(), hitter.Clone(), Wall(PartCatalog.LegPillar) };
            var report = Fight(squad, EnemyCatalog.FailedSuperhuman);
            var slots = Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == Side.Enemy).Select(e => e.Target.Slot).ToList();
            Assert.AreEqual(0, slots[0]);
            Assert.AreEqual(3, slots[1]);
            Assert.AreEqual(4, slots[2]);
        }

        [Test]
        public void Vaccine_DisablesAHead_AndGasIgnoresArmor()
        {
            var vaccine = Fight(new[] { Wall(), Wall() }, EnemyCatalog.ScientistVaccine);
            var broken = Of(vaccine, BattleEventType.PartBroken).First();
            Assert.AreEqual(3, broken.Round);
            Assert.AreEqual(PartKind.Head, broken.Part);
            Assert.IsTrue(Of(vaccine, BattleEventType.Activate).Any(e => e.Actor == broken.Target && e.Trigger == Trigger.OnTurn && e.Round == 4),
                "mất đầu thì ra đòn khi đến lượt");

            var police = Build(PartCatalog.HeadDog, PartCatalog.TorsoPolice, PartCatalog.ArmClaw, PartCatalog.GeneGiant);
            var gas = Fight(new[] { police, police.Clone() }, EnemyCatalog.ScientistGas);
            CollectionAssert.AreEqual(new[] { 1, 1 }, Of(gas, BattleEventType.Fatigue).Where(e => e.Round == 3).Select(e => e.Amount));
        }

        [Test]
        public void Sawyer_BreaksTheArm_LeavingAWeakBite()
        {
            var claw = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun);
            var report = Fight(new[] { claw }, With(EnemyCatalog.Sawyer, 50));
            var hits = Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == Side.Player).Select(e => e.Amount).ToList();
            Assert.AreEqual(3, hits[0]);
            Assert.AreEqual(1, hits[1]);
            Assert.AreEqual(1, Of(report, BattleEventType.PartBroken).Count(), "không còn tay để mất lần nữa");
        }

        [Test]
        public void Sawyer_TakesOnlyOneOfTwoArms()
        {
            var twoArms = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun, PartCatalog.GeneExtraArm, PartCatalog.ArmClaw);
            var report = Fight(new[] { twoArms }, With(EnemyCatalog.Sawyer, 50));
            var second = Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == Side.Player && e.Round == 3).Select(e => e.Amount);
            // Tay cào mọc thêm có 3 độ bền nên hỏng ở đòn thứ hai, tay súng còn nguyên.
            CollectionAssert.AreEqual(new[] { 3 }, second);
        }

        [Test]
        public void GnawDog_BreakingLegs_DoesNotGrantAnExtraTurn()
        {
            var fast = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.LegDog);
            var report = Fight(new[] { fast }, With(EnemyCatalog.GnawDog, 50));
            Assert.AreEqual(PartKind.Leg, Of(report, BattleEventType.PartBroken).First().Part);
            for (int round = 1; round <= 3; round++)
                Assert.AreEqual(1, Of(report, BattleEventType.Activate).Count(e => e.Actor.Side == Side.Player && e.Round == round));
            Assert.AreEqual(Side.Enemy, Of(report, BattleEventType.Activate).First(e => e.Round == 2).Actor.Side, "mất chân thì đi cuối vòng");
        }

        [Test]
        public void SpiderLegs_DodgeAlsoProtectsTheParts()
        {
            var spider = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.LegSpider);
            var report = Fight(new[] { spider }, With(EnemyCatalog.Sawyer, 50));
            Assert.AreEqual(2, Of(report, BattleEventType.PartWorn).First().Round);
        }

        // ---------- Trận cuối ----------

        static EnemyDef[] Final(EnemyDef first, EnemyDef second) => Encounter.ForFinal(first, second).Slots;

        [Test]
        public void EveryPairOfBosses_HasMinions()
        {
            foreach (var first in EnemyCatalog.FirstBosses)
                foreach (var second in EnemyCatalog.SecondBosses)
                {
                    var slots = Final(first, second);
                    Assert.AreEqual(2, slots.Count(e => e != null && e.IsMinion));
                    Assert.IsTrue(slots[4].IsStitcher);
                }
        }

        [Test]
        public void FinalScientist_DrawsBloodFromAMinion()
        {
            // 9 phát súng mỗi vòng 27 sát thương vào hàng sau: ông ta gục khi hai đệ còn nguyên.
            var gunner = Build(PartCatalog.HeadSoldier, PartCatalog.TorsoFat, PartCatalog.ArmGun, PartCatalog.GeneExtraArm, PartCatalog.ArmGun);
            var report = Fight(Enumerable.Range(0, 6).Select(_ => gunner.Clone()).ToArray(), Final(EnemyCatalog.MorgueDirector, EnemyCatalog.ArmoredTruck));
            var draw = Of(report, BattleEventType.BloodDraw).First();
            Assert.AreEqual("Đệ Xe bọc thép", draw.Actor.Name, "rút đệ nhiều máu nhất");
            Assert.AreEqual(15, draw.HpAfter);
            Assert.IsTrue(report.Won);
        }

        [Test]
        public void FinalFight_AddsHpToTheScientistAndHisMinions()
        {
            var final = Encounter.ForFinal(EnemyCatalog.PoliceChief, EnemyCatalog.ArmoredTruck);
            foreach (var enemy in final.Slots.Where(e => e != null)) Assert.AreEqual(enemy.Hp + RunRules.FinalBonusHp, final.MaxHpOf(enemy));
        }

        [Test]
        public void FinalScientist_RestitchesEachMinionOnce()
        {
            // Bom chỉ trúng hàng trước nên hai đệ gục trước, ông ta khâu lại ở vòng 3 và 6.
            var bomber = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmBomb, PartCatalog.GeneGiant);
            var report = Fight(Enumerable.Range(0, 5).Select(_ => bomber.Clone()).ToArray(), Final(EnemyCatalog.PoliceChief, EnemyCatalog.FailedSuperhuman));
            var restitched = Of(report, BattleEventType.Revive).ToList();
            Assert.IsNotEmpty(restitched);
            Assert.IsTrue(restitched.All(e => e.Round % 3 == 0 && e.Target.Enemy.IsMinion && e.HpAfter == e.Target.MaxHp / 2));
            Assert.AreEqual(restitched.Count, restitched.Select(e => e.Target).Distinct().Count());
        }

        // ---------- Luật của run ảnh hưởng tới trận ----------

        [Test]
        public void Boxer_GivesTheTopFrontZombieAnExtraTurn()
        {
            var squad = new[] { Bait(), Bait() };
            var report = Battle.Run(squad, new[] { new EnemyDef("Bao cát", 50, new Strike(StrikeTarget.BackOne, 1)) }, 1, new BattleOptions { TopFrontExtraTurn = true });
            var counts = Of(report, BattleEventType.Activate).Where(e => e.Round == 1 && e.Actor.Side == Side.Player).GroupBy(e => e.Actor.Slot).ToDictionary(g => g.Key, g => g.Count());
            Assert.AreEqual(2, counts[0]);
            Assert.AreEqual(1, counts[1]);
        }

        [Test]
        public void Heart_RevivesTheChosenZombieOnce_WithHalfHp()
        {
            var fat = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            var report = Battle.Run(new[] { fat }, new[] { new EnemyDef("Địch", 50, new Strike(StrikeTarget.FrontOne, 8)) }, 1, new BattleOptions { HeartSlot = 0 });
            var revive = Of(report, BattleEventType.Revive).Single();
            Assert.AreEqual(4, revive.HpAfter);
            Assert.IsFalse(report.Won);
        }

        [Test]
        public void BonusHp_AppliesToNormalEnemiesOnly()
        {
            var report = Battle.Run(new[] { Wall() }, new[] { EnemyCatalog.Civilian, EnemyCatalog.PoliceChief }, 1, new BattleOptions { EnemyBonusHp = 5 });
            Assert.AreEqual(8, report.Fighters.First(f => f.Enemy == EnemyCatalog.Civilian).MaxHp);
            Assert.AreEqual(20, report.Fighters.First(f => f.Enemy == EnemyCatalog.PoliceChief).MaxHp);
        }

        [Test]
        public void LevelTwoAbilities_AreStronger()
        {
            var two = new AbilitySet(AbilityCatalog.Fuse, AbilityCatalog.Fuse, AbilityCatalog.RiseAgain, AbilityCatalog.RiseAgain);
            Assert.AreEqual(2, two.LevelOf(AbilityCatalog.Fuse));
            Assert.IsFalse(two.CanTake(AbilityCatalog.Fuse));
            var dummy = new EnemyDef("Địch", 50, new Strike(StrikeTarget.FrontOne, 9));
            var report = Battle.Run(new[] { Bait(), Bait(), Bait() }, new[] { dummy, dummy }, 1, two);
            Assert.AreEqual(2, Of(report, BattleEventType.Revive).Count());
            var fuse = Of(report, BattleEventType.Ability).First(e => e.Ability == AbilityCatalog.Fuse);
            Assert.AreEqual(2, Of(report, BattleEventType.Hit).Count(e => e.Group == fuse.Group), "cấp 2 nổ cả hàng trước");
        }

        [Test]
        public void SpareThreadAndHunger()
        {
            Assert.AreEqual(6, new AbilitySet(AbilityCatalog.SpareThread).MaxHpOf(Bait(), 0));
            Assert.AreEqual(2, new AbilitySet(AbilityCatalog.SpareThread).MaxHpOf(Bait(), 1));
            var report = Battle.Run(new[] { Bait() }, new[] { new EnemyDef("Địch", 50, new Strike(StrikeTarget.FrontOne, 1)) }, 1, new AbilitySet(AbilityCatalog.Hunger));
            Assert.AreEqual(2, Of(report, BattleEventType.Activate).Count(e => e.Round == 1 && e.Actor.Side == Side.Player));
        }
    }
}
