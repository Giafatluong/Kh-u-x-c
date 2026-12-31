using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    /// <summary>Độ bền, Não, combo và ghép cấp.</summary>
    public class SewingTests
    {
        static ZombieBuild Build(PartDef head, PartDef torso, PartDef arm, params PartDef[] extra)
        {
            var build = new ZombieBuild(head, torso, arm);
            foreach (var part in extra) build.Sew(build.BestSlotFor(part).Value, part);
            return build;
        }

        static ZombieBuild Basic(params PartDef[] extra) => Build(PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmClaw, extra);
        static EnemyDef Dummy(int hp = 50, int damage = 1) => new EnemyDef("Bao cát", hp, new Strike(StrikeTarget.FrontOne, damage));
        static IEnumerable<BattleEvent> Of(BattleReport report, BattleEventType type) => report.Events.Where(e => e.Type == type);
        static List<BattleEvent> PlayerHits(BattleReport report) => Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == Side.Player).ToList();

        static Run Sewing(int seed = 1, RunSetup setup = null)
        {
            var run = new Run(seed, setup);
            run.Go(0);
            return run;
        }

        /// <summary>Mua tới khi trong kho có bộ phận này.</summary>
        static void Give(Run run, PartDef part, int count = 1)
        {
            // Khâu rồi tháo ra là cách công khai duy nhất để đưa một bộ phận bất kỳ vào kho.
            for (int i = 0; i < count; i++)
            {
                run.Squad[5] = new ZombieBuild(PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmClaw);
                var slot = run.Squad[5].BestSlotFor(part).Value;
                run.Squad[5].Sew(slot, part);
                run.Unsew(5, slot);
            }
            run.Squad[5] = new ZombieBuild();
        }

        // ---------- Độ bền ----------

        [Test]
        public void MutantTakesTwoDurability_SoASturdyHeadSurvivesOnce()
        {
            var chewer = new EnemyDef("Kẻ nhai sọ", 50, EnemyCatalog.SkullChewer.Strikes) { Breaks = PartKind.Head };
            var report = Battle.Run(new[] { Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw) }, new[] { chewer }, 1);
            var worn = Of(report, BattleEventType.PartWorn).Single();
            Assert.AreEqual(1, worn.Amount);
            Assert.AreEqual(1, Of(report, BattleEventType.PartBroken).Count());
            Assert.AreEqual(3, report.Fighters[0].Worn[(int)SewSlot.Head]);
        }

        [Test]
        public void BattleDoesNotChangeTheBuildItself()
        {
            var build = Basic(PartCatalog.LegDog);
            Battle.Run(new[] { build }, new[] { EnemyCatalog.Sawyer, EnemyCatalog.GnawDog }, 1);
            Assert.IsFalse(ZombieBuild.AllSlots.Any(build.IsWorn));
        }

        [Test]
        public void BrokenParts_StopWorkingFromTheStart()
        {
            var build = Build(PartCatalog.HeadDog, PartCatalog.TorsoNormal, PartCatalog.ArmGun, PartCatalog.LegPillar);
            build.Wear(SewSlot.Head, 9);
            build.Wear(SewSlot.Arm, 9);
            build.Wear(SewSlot.Leg, 9);
            Assert.AreEqual(4, build.MaxHp, "chân cột hỏng thì không thêm máu");
            Assert.AreEqual(TurnOrder.Last, build.Order);
            StringAssert.Contains("Hỏng Đầu chó, Tay súng, Chân cột", build.Sentence);
            var report = Battle.Run(new[] { build }, new[] { Dummy() }, 1);
            var first = Of(report, BattleEventType.Activate).First(e => e.Actor.Side == Side.Player);
            Assert.AreEqual(Trigger.OnTurn, first.Trigger);
            Assert.AreEqual(1, first.Round);
            Assert.AreEqual(1, PlayerHits(report)[0].Amount);
        }

        [Test]
        public void DeadZombieLosesOneDurability_AndRepairCostsMeat()
        {
            var run = Sewing();
            run.Squad[1] = new ZombieBuild();
            run.Squad[0] = Build(PartCatalog.HeadNurse, PartCatalog.TorsoThin, PartCatalog.ArmBomb);
            Assert.IsFalse(run.Fight().Won);
            Assert.AreEqual(1, run.WearNotes.Count);
            var slot = ZombieBuild.AllSlots.Single(run.Squad[0].IsWorn);
            Assert.AreEqual(1, run.Squad[0].DurabilityOf(slot));

            Assert.IsFalse(run.Repair(0, slot), "đang chọn đường thì chưa vá được");
            run.Go(Enumerable.Range(0, run.Paths.Count).First(i => run.Paths[i].Event == null));
            int meat = run.Meat;
            Assert.IsTrue(run.Repair(0, slot));
            Assert.AreEqual(meat - 1, run.Meat);
            Assert.IsFalse(run.Repair(0, slot), "đã lành");
        }

        [Test]
        public void WornPartKeepsItsDurability_WhenMoved()
        {
            var run = Sewing();
            run.Squad[0].Wear(SewSlot.Arm, 2);
            run.Unsew(0, SewSlot.Arm);
            Assert.AreEqual(1, run.Stash.Single().Durability);
            Assert.IsTrue(run.Sew(0, SewSlot.Arm, PartCatalog.ArmClaw));
            Assert.AreEqual(1, run.Squad[0].DurabilityOf(SewSlot.Arm));
            Assert.IsEmpty(run.Stash);
        }

        [Test]
        public void RightArmRepairsForFree_AndNightNurseRepairsTwo()
        {
            var run = Sewing(1, new RunSetup { Powers = new List<HiddenPart> { HiddenPart.RightArm } });
            run.Squad[0].Wear(SewSlot.Head, 2);
            Assert.IsTrue(run.Repair(0, SewSlot.Head));
            Assert.AreEqual(10, run.Meat);
            Assert.IsTrue(run.Repair(0, SewSlot.Head));
            Assert.AreEqual(9, run.Meat);

            var nurse = Sewing(1, new RunSetup { Body = BodyCatalog.NightNurse });
            Assert.AreEqual(1, nurse.CountOf(PartCatalog.HeadNurse));
            Assert.AreEqual(3, nurse.Abilities.MaxHpOf(nurse.Squad[0], 0));
            nurse.Squad[0].Wear(SewSlot.Head, 2);
            nurse.Repair(0, SewSlot.Head);
            Assert.AreEqual(3, nurse.Squad[0].DurabilityOf(SewSlot.Head));
            Assert.AreEqual(9, nurse.Meat);
        }

        [Test]
        public void RightArmIsHiddenInHardFights_AndNeedsNoDeaths()
        {
            var run = new Run(1);
            var hard = Enumerable.Range(1, 50).SelectMany(seed => Encounter.Paths(3, 2, new List<string>(), new System.Random(seed))).First(e => e.IsHard);
            var report = Battle.Run(new[] { Basic() }, new[] { EnemyCatalog.Civilian }, 1);
            Assert.IsTrue(report.Won);
            Assert.AreEqual(HiddenPart.RightArm, HiddenParts.FoundIn(hard, report));
            report.Fighters[0].Died = true;
            Assert.IsNull(HiddenParts.FoundIn(hard, report));
            var profile = new Profile();
            report.Fighters[0].Died = false;
            profile.Record(run, hard, report);
            Assert.IsTrue(profile.IsUnlocked(BodyCatalog.NightNurse));
        }

        [Test]
        public void Scalpel_WearsEveryPartOfTheHealthiest()
        {
            var fat = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.GeneGiant, PartCatalog.LegSpider);
            var report = Battle.Run(new[] { fat, Basic() }, new[] { EnemyCatalog.ScientistScalpel }, 1);
            var worn = Of(report, BattleEventType.PartWorn).Where(e => e.Round == 3).ToList();
            CollectionAssert.AreEquivalent(new[] { PartKind.Head, PartKind.Arm, PartKind.Leg }, worn.Select(e => e.Part));
            Assert.IsTrue(worn.All(e => e.Target.Slot == 0));
        }

        [Test]
        public void Injector_TurnsOffAGeneUntilTheEndOfTheBattle()
        {
            var twoArms = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.GeneExtraArm, PartCatalog.ArmGun);
            var injector = new EnemyDef("Lính tiêm", 40, EnemyCatalog.Injector.Strikes) { Breaks = PartKind.Gene };
            var report = Battle.Run(new[] { Basic(), twoArms }, new[] { injector }, 1);
            var broken = Of(report, BattleEventType.PartBroken).Single();
            Assert.AreEqual(1, broken.Target.Slot, "nhắm con có nhiều gen nhất");
            Assert.AreEqual(8, broken.MaxHpAfter, "mất cả tật giảm 2 máu");
            Assert.AreEqual(1, PlayerHits(report).Count(e => e.Actor.Slot == 1 && e.Round == 2), "tay mọc thêm ngừng hoạt động");
            Assert.IsTrue(report.Fighters[1].Worn.All(w => w == 0));
        }

        // ---------- Não ----------

        static BattleEvent FirstHit(PartDef brain, PartDef arm, params EnemyDef[] enemies) =>
            PlayerHits(Battle.Run(new[] { Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, arm, brain) }, enemies, 1))[0];

        [Test]
        public void Brains_ChooseTheTarget()
        {
            EnemyDef weak = Dummy(3), strong = Dummy(9), middle = Dummy(5);
            Assert.AreEqual(1, FirstHit(PartCatalog.BrainHound, PartCatalog.ArmClaw, middle, weak, strong).Target.Slot);
            Assert.AreEqual(2, FirstHit(PartCatalog.BrainButcher, PartCatalog.ArmClaw, middle, weak, strong).Target.Slot);
            Assert.AreEqual(4, FirstHit(PartCatalog.BrainHunter, PartCatalog.ArmClaw, middle, null, null, null, weak).Target.Slot);
            Assert.AreEqual(0, FirstHit(PartCatalog.BrainHunter, PartCatalog.ArmClaw, middle).Target.Slot, "không còn hàng sau thì đánh như thường");
        }

        [Test]
        public void RowStrikeWithABrain_HitsTheRowOfTheTarget()
        {
            var report = Battle.Run(new[] { Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmBomb, PartCatalog.BrainHunter) },
                new[] { Dummy(), Dummy(), null, Dummy(), Dummy(), Dummy() }, 1);
            var group = PlayerHits(report)[0].Group;
            CollectionAssert.AreEqual(new[] { 3, 4, 5 }, PlayerHits(report).Where(e => e.Group == group).Select(e => e.Target.Slot));
        }

        [Test]
        public void SoldierBrain_FollowsAnAlly_WithOneMoreDamage()
        {
            var gunner = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun);
            var follower = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.BrainSoldier);
            var hits = PlayerHits(Battle.Run(new[] { gunner, follower }, new[] { Dummy(), null, null, Dummy() }, 1));
            Assert.AreEqual(3, hits[1].Target.Slot);
            Assert.AreEqual(3, hits[1].Amount);
        }

        [Test]
        public void AvengerBrain_StrikesWhoeverHitTheSquad()
        {
            var avenger = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.BrainAvenger);
            var medic = new EnemyDef("Đứng yên", 50, new Strike(StrikeTarget.WeakestAlly, 1));
            var hits = PlayerHits(Battle.Run(new[] { avenger }, new[] { medic, Dummy() }, 1));
            Assert.AreEqual(0, hits[0].Target.Slot, "chưa ai đánh thì theo Tay");
            Assert.AreEqual(1, hits[1].Target.Slot);
        }

        [Test]
        public void BrainSucker_BreaksABrainInOneHit()
        {
            var build = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmClaw, PartCatalog.BrainHunter);
            var sucker = new EnemyDef("Kẻ hút não", 50, EnemyCatalog.BrainSucker.Strikes) { Breaks = PartKind.Brain };
            var hits = PlayerHits(Battle.Run(new[] { build }, new[] { sucker, null, null, Dummy() }, 1));
            Assert.AreEqual(3, hits[0].Target.Slot);
            Assert.AreEqual(0, hits[1].Target.Slot);
        }

        [Test]
        public void Sentence_NamesTheTargetOfTheBrain()
        {
            StringAssert.Contains("cào 2 lần vào địch ít máu nhất, mỗi lần 1 sát thương",
                Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmTalon, PartCatalog.BrainHound).Sentence);
            StringAssert.Contains("lên cả hàng của một địch hàng sau",
                Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmBomb, PartCatalog.BrainHunter).Sentence);
        }

        [Test]
        public void Shop_SellsBrainsAfterTheFirstBoss_AndNeverTheSaw()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var run = Sewing(seed);
                Assert.IsFalse(run.Shop.Any(p => p.Kind == PartKind.Brain || p == PartCatalog.ArmSaw));
            }
            Assert.AreEqual(4, RunRules.PriceOf(PartCatalog.BrainHound));
        }

        // ---------- Tay cưa ----------

        [Test]
        public void Saw_WeakensTheTarget_ButNeverBelowOne()
        {
            var saw = Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmSaw);
            var report = Battle.Run(new[] { saw }, new[] { Dummy(50, 3) }, 1);
            var taken = Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == Side.Enemy).Select(e => e.Amount).Take(4).ToList();
            CollectionAssert.AreEqual(new[] { 2, 1, 1, 1 }, taken);
            CollectionAssert.Contains(EnemyCatalog.Sawyer.Drops, PartCatalog.ArmSaw);
        }

        // ---------- Combo ----------

        static ZombieBuild Whole(ComboDef combo) => Build(combo.Parts[0], combo.Parts[1], combo.Parts[2]);

        [Test]
        public void Combos_EachUsesOneHeadTorsoArm_AndNoPartTwice()
        {
            foreach (var combo in ComboCatalog.All)
            {
                CollectionAssert.AreEqual(new[] { PartKind.Head, PartKind.Torso, PartKind.Arm }, combo.Parts.Select(p => p.Kind), combo.Name);
                CollectionAssert.AreEqual(new[] { combo }, Whole(combo).Combos);
            }
            CollectionAssert.AllItemsAreUnique(ComboCatalog.All.SelectMany(c => c.Parts));
        }

        [Test]
        public void Combo_NeedsAllThreePartsWorking_LevelTwoCounts()
        {
            var build = Build(PartCatalog.HeadCrushed.Upgraded, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            CollectionAssert.Contains(build.Combos, ComboCatalog.SpikedFlesh);
            StringAssert.Contains("Combo Gai thịt", build.Sentence);
            build.Wear(SewSlot.Arm, 9);
            Assert.IsEmpty(build.Combos);
            Assert.IsEmpty(Build(PartCatalog.HeadCrushed, PartCatalog.TorsoThin, PartCatalog.ArmClaw).Combos);
        }

        [Test]
        public void Combo_HelpsOnlyTheZombieWearingIt()
        {
            var report = Battle.Run(new[] { Whole(ComboCatalog.Sharpshooter), Build(PartCatalog.HeadNormal, PartCatalog.TorsoFat, PartCatalog.ArmGun) }, new[] { Dummy(50) }, 1);
            var hits = Of(report, BattleEventType.Hit).Where(e => e.Round == 1 && e.Actor.Side == Side.Player).ToList();
            Assert.AreEqual(4, hits.Single(e => e.Actor.StartSlot == 0).Amount);
            Assert.AreEqual(3, hits.Single(e => e.Actor.StartSlot == 1).Amount);
            var told = Of(report, BattleEventType.Combo).Single();
            Assert.AreEqual(0, told.Target.StartSlot);
            Assert.AreEqual(ComboCatalog.Sharpshooter, told.Combo);
        }

        [Test]
        public void MadDog_StrikesTwiceWhenTheBattleStarts()
        {
            var report = Battle.Run(new[] { Whole(ComboCatalog.MadDog), Basic() }, new[] { Dummy() }, 1);
            Assert.AreEqual(2, Of(report, BattleEventType.Activate).Count(e => e.Trigger == Trigger.OnBattleStart));
        }

        [Test]
        public void Breachers_BlockTheFirstTwoHits()
        {
            var report = Battle.Run(new[] { Whole(ComboCatalog.Breachers) }, new[] { Dummy(50, 3) }, 1);
            CollectionAssert.AreEqual(new[] { 1, 2 }, Of(report, BattleEventType.Block).Select(e => e.Round));
        }

        [Test]
        public void LastShift_HealsTwoMore()
        {
            var report = Battle.Run(new[] { Whole(ComboCatalog.LastShift) }, new[] { Dummy(50, 3) }, 1);
            Assert.AreEqual(3, Of(report, BattleEventType.Heal).First().Amount, "thân y tế hồi 1, thêm 2");
        }

        [Test]
        public void PlagueNest_BleedsTwoMore() => Assert.AreEqual(3, Whole(ComboCatalog.PlagueNest).StrikesWith(AbilitySet.None).Single().Bleed);

        [Test]
        public void Surgery_HealsByTheDamageDealt()
        {
            var surgeon = Build(PartCatalog.HeadDoctor, PartCatalog.TorsoSoldier, PartCatalog.ArmSaw, PartCatalog.GeneTwoHeads, PartCatalog.HeadNormal);
            var report = Battle.Run(new[] { surgeon }, new[] { Dummy(50, 3) }, 1);
            Assert.IsTrue(Of(report, BattleEventType.Heal).Any(e => e.Actor == e.Target && e.Amount > 0));
        }

        // ---------- Ghép cấp ----------

        [Test]
        public void ThreeOfAKind_MergeIntoLevelTwo()
        {
            var run = Sewing();
            Give(run, PartCatalog.TorsoThin, 2);
            Assert.IsFalse(run.Merge(PartCatalog.TorsoThin));
            Give(run, PartCatalog.TorsoThin);
            Assert.IsTrue(run.Merge(PartCatalog.TorsoThin));
            Assert.AreEqual(0, run.CountOf(PartCatalog.TorsoThin));
            Assert.AreEqual(1, run.CountOf(PartCatalog.TorsoThin.Upgraded));
            Assert.IsNull(PartCatalog.LegDog.Upgraded);
            Assert.IsNull(PartCatalog.TorsoThin.Upgraded.Upgraded, "cấp 2 là cao nhất");
        }

        [Test]
        public void LevelTwoParts_AreStronger()
        {
            Assert.AreEqual(3, PartCatalog.TorsoThin.Upgraded.Hp);
            Assert.AreEqual(8, PartCatalog.TorsoMedic.Upgraded.Hp);
            Assert.AreEqual("8 máu, hồi 1 máu cuối mỗi vòng", PartCatalog.TorsoMedic.Upgraded.Description);
            Assert.AreEqual(3, PartCatalog.ArmClaw.Upgraded.Strike.Amount);
            Assert.AreEqual(3, PartCatalog.ArmTalon.Upgraded.Strike.Hits);
            Assert.AreEqual(1, PartCatalog.ArmSaw.Upgraded.Strike.Weaken);

            var dog = Build(PartCatalog.HeadDog.Upgraded, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            Assert.AreEqual(2, Of(Battle.Run(new[] { dog }, new[] { Dummy() }, 1), BattleEventType.Activate).Count(e => e.Actor.Side == Side.Player));
            var normal = Build(PartCatalog.HeadNormal.Upgraded, PartCatalog.TorsoFat, PartCatalog.ArmClaw);
            var turns = Of(Battle.Run(new[] { normal }, new[] { Dummy() }, 1), BattleEventType.Activate).Where(e => e.Actor.Side == Side.Player).ToList();
            Assert.AreEqual(2, turns.Count(e => e.Round == 1));
            Assert.AreEqual(1, turns.Count(e => e.Round == 2));
        }

        [Test]
        public void LevelTwoThinTorso_StillCountsAsThin()
        {
            var thin = Build(PartCatalog.HeadNormal, PartCatalog.TorsoThin.Upgraded, PartCatalog.ArmClaw);
            Assert.IsTrue(new AbilitySet(AbilityCatalog.Hunger).IsHungry(thin));
        }
    }
}