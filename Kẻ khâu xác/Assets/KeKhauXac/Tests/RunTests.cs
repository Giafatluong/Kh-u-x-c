using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    public class RunTests
    {
        /// <summary>Thay bầy bằng 6 con rất khỏe để chắc chắn thắng mọi trận.</summary>
        /// <summary>Đủ mạnh để thắng mọi trận. Gọi lại trước mỗi trận thì bộ phận luôn còn mới.</summary>
        static void MakeStrong(Run run)
        {
            for (int i = 0; i < run.Squad.Length; i++)
            {
                var strong = new ZombieBuild(PartCatalog.HeadSoldier.Upgraded, PartCatalog.TorsoFat.Upgraded, PartCatalog.ArmBomb.Upgraded);
                strong.Sew(SewSlot.Gene1, PartCatalog.GeneExtraArm);
                strong.Sew(SewSlot.Gene2, PartCatalog.GeneGiant);
                strong.Sew(SewSlot.Arm2, PartCatalog.ArmGun.Upgraded);
                strong.Sew(SewSlot.Leg, PartCatalog.LegPillar);
                run.Squad[i] = strong;
            }
        }

        /// <summary>Chỉ còn một con không ra đòn được lần nào, nên chắc chắn thua.</summary>
        static void MakeWeak(Run run)
        {
            for (int i = 0; i < run.Squad.Length; i++) run.Squad[i] = new ZombieBuild();
            run.Squad[0] = new ZombieBuild(PartCatalog.HeadNurse, PartCatalog.TorsoThin, PartCatalog.ArmClaw);
        }

        static BattleReport Fight(Run run, int path = 0)
        {
            if (run.Phase == RunPhase.Path) Assert.IsTrue(run.Go(path));
            return run.Fight();
        }

        static void WinAndSkip(Run run)
        {
            Assert.IsTrue(Fight(run).Won, $"trận {run.FightNumber}");
            run.SkipLoot();
            run.SkipAbility();
        }

        static Run StrongRunAt(int fightNumber, int seed = 1, RunSetup setup = null)
        {
            var run = new Run(seed, setup);
            MakeStrong(run);
            while (run.FightNumber < fightNumber)
            {
                WinAndSkip(run);
                MakeStrong(run);
            }
            return run;
        }

        static Run Sewing(int seed = 1, RunSetup setup = null)
        {
            var run = new Run(seed, setup);
            run.Go(0);
            return run;
        }

        // ---------- Đầu run, cửa hàng, khâu ----------

        [Test]
        public void NewRun_StartsLikeTheGdd()
        {
            var run = new Run(1);
            Assert.AreEqual(RunPhase.Path, run.Phase);
            Assert.AreEqual(2, run.Squad.Count(z => z.IsComplete));
            Assert.AreEqual(10, run.Meat);
            Assert.AreEqual(5, run.Shop.Count(p => p != null));
            Assert.IsTrue(PartCatalog.All.All(p => run.CountOf(p) == 0));
        }

        [Test]
        public void Buying_CostsMeat_AndStopsWhenPoor()
        {
            var run = Sewing();
            var part = run.Shop[0];
            Assert.IsTrue(run.Buy(0));
            Assert.AreEqual(10 - RunRules.PriceOf(part), run.Meat);
            Assert.AreEqual(1, run.CountOf(part));
            Assert.IsFalse(run.Buy(0), "món đã mua không mua lại được");

            while (run.Reroll()) { }
            Assert.AreEqual(0, run.Meat);
            Assert.IsFalse(run.Buy(1));
            Assert.AreEqual(-1, run.BuyZombie());
        }

        [Test]
        public void BuyingZombie_FillsFirstEmptySlot()
        {
            var run = Sewing();
            Assert.AreEqual(2, run.BuyZombie());
            Assert.AreEqual(6, run.Meat);
            Assert.IsTrue(run.Squad[2].IsComplete);
        }

        [Test]
        public void Sewing_MovesPartsBetweenStashAndZombie()
        {
            var run = Sewing();
            run.Unsew(1, SewSlot.Arm);
            Assert.AreEqual(1, run.CountOf(PartCatalog.ArmClaw));
            Assert.IsNotNull(run.FightProblem);
            Assert.IsTrue(run.Sew(1, SewSlot.Arm, PartCatalog.ArmClaw));
            Assert.AreEqual(0, run.CountOf(PartCatalog.ArmClaw));
            Assert.IsFalse(run.Sew(0, SewSlot.Arm, PartCatalog.ArmClaw), "kho đã hết");
            Assert.IsNull(run.FightProblem);
        }

        [Test]
        public void Shop_SellsLegsOnlyFromThirdFight_AndNeverGenes()
        {
            bool sawLegs = false;
            for (int seed = 0; seed < 60; seed++)
            {
                var run = StrongRunAt(1, seed);
                Assert.IsFalse(run.Shop.Any(p => p.Kind == PartKind.Leg || p.Kind == PartKind.Gene));
                WinAndSkip(run);
                Assert.IsFalse(run.Shop.Any(p => p.Kind == PartKind.Leg));
                WinAndSkip(run);
                sawLegs |= run.Shop.Any(p => p.Kind == PartKind.Leg);
            }
            Assert.IsTrue(sawLegs);
        }

        // ---------- Chặng, đường đi và trùm ----------

        [Test]
        public void TwelveFights_WithBossesAt4_8_12()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var run = new Run(seed);
                MakeStrong(run);
                for (int fight = 1; fight <= 12; fight++)
                {
                    Assert.AreEqual(fight, run.FightNumber);
                    Assert.AreEqual(fight % 4 == 0 ? RunPhase.Sewing : RunPhase.Path, run.Phase, $"trận {fight}");
                    if (run.Phase == RunPhase.Path) run.Go(run.Paths.Count - 1);
                    Assert.AreEqual(fight % 4 == 0 ? fight / 4 : 0, run.Encounter.BossStage);
                    int mutants = run.Encounter.Slots.Count(e => e != null && e.IsMutant);
                    Assert.AreEqual(fight <= 4 ? 0 : fight <= 8 ? 2 : 3, mutants, $"{run.Encounter.Name} trận {fight}");
                    WinAndSkip(run);
                    MakeStrong(run);
                }
                Assert.AreEqual(RunPhase.Won, run.Phase);
            }
        }

        [Test]
        public void Paths_OfferOneHardFight_FromFightThree()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var run = new Run(seed, new RunSetup { Powers = new List<HiddenPart> { HiddenPart.LeftLeg } });
                MakeStrong(run);
                for (int fight = 1; fight < 12; fight++)
                {
                    if (run.Phase == RunPhase.Path)
                    {
                        Assert.AreEqual(3, run.Paths.Count, "Dò đường cho 3 điểm đến");
                        Assert.AreEqual(3, run.Paths.Select(p => p.Name).Distinct().Count());
                        Assert.AreEqual(fight < 3 ? 0 : 1, run.Paths.Count(p => p.IsHard));
                    }
                    WinAndSkip(run);
                }
            }
            Assert.AreEqual(2, new Run(1).Paths.Count);
        }

        [Test]
        public void Bosses_AreFixedInFirstRun_AndAvoidLastRun()
        {
            var first = new Run(5, new RunSetup { FixedBosses = true });
            CollectionAssert.AreEqual(new[] { EnemyCatalog.PoliceChief, EnemyCatalog.ArmoredTruck, EnemyCatalog.ScientistVaccine }, first.Bosses);
            var avoid = new RunSetup { AvoidBosses = new List<string> { EnemyCatalog.PoliceChief.Name, EnemyCatalog.ArmoredTruck.Name } };
            var seen = Enumerable.Range(0, 60).SelectMany(seed => new Run(seed, avoid).Bosses).Distinct().ToList();
            Assert.IsFalse(seen.Contains(EnemyCatalog.PoliceChief) || seen.Contains(EnemyCatalog.ArmoredTruck));
            Assert.AreEqual(7, seen.Count, "2 trùm chặng 1, 2 trùm chặng 2, 3 dụng cụ");
        }

        [Test]
        public void Evade_ReplacesOneNormalFight_OncePerRun()
        {
            var run = Sewing(1, new RunSetup { Powers = new List<HiddenPart> { HiddenPart.RightLeg } });
            var before = run.Encounter.Name;
            Assert.IsTrue(run.Evade());
            Assert.AreNotEqual(before, run.Encounter.Name);
            Assert.IsFalse(run.Evade());
            Assert.IsFalse(Sewing().CanEvade, "chưa tìm được Chân phải");
            var boss = StrongRunAt(4, 1, new RunSetup { Powers = new List<HiddenPart> { HiddenPart.RightLeg } });
            Assert.IsFalse(boss.CanEvade, "không lách được trùm");
        }

        // ---------- Phần thưởng ----------

        [Test]
        public void NormalWin_LetsYouTakeOneOfThree()
        {
            var run = StrongRunAt(1);
            Fight(run);
            Assert.AreEqual(RunPhase.Loot, run.Phase);
            Assert.AreEqual(3, run.LootParts.Distinct().Count());
            Assert.IsEmpty(run.LootGenes);

            var part = run.LootParts[0];
            Assert.IsTrue(run.TakeLoot(part));
            Assert.AreEqual(1, run.CountOf(part));
            Assert.AreEqual(2, run.FightNumber);
        }

        [Test]
        public void HardWin_LetsYouTakeTwoOfFour_AndOneGeneOfTwo()
        {
            var run = StrongRunAt(3);
            Fight(run, run.Paths.ToList().FindIndex(p => p.IsHard));
            Assert.AreEqual(4, run.LootParts.Distinct().Count());
            Assert.AreEqual(2, run.LootGenes.Distinct().Count());

            run.TakeLoot(run.LootParts[0]);
            run.TakeLoot(run.LootParts[0]);
            Assert.IsFalse(run.TakeLoot(run.LootParts[0]), "đã đủ hai bộ phận");
            Assert.AreEqual(RunPhase.Loot, run.Phase);
            run.TakeLoot(run.LootGenes[0]);
            Assert.AreEqual(4, run.FightNumber);
        }

        [Test]
        public void BossGivesAGene_AndMutantsGiveOneMorePick()
        {
            var run = StrongRunAt(4);
            Fight(run);
            Assert.AreEqual(1, run.PartPicksLeft);
            Assert.AreEqual(1, run.GenePicksLeft);
            run.SkipLoot();
            run.SkipAbility();
            Fight(run, run.Paths.ToList().FindIndex(p => !p.IsHard));
            Assert.AreEqual(2, run.PartPicksLeft);
            Assert.AreEqual(4, run.LootParts.Distinct().Count());
        }

        [Test]
        public void MeatDoesNotCarryOver()
        {
            var run = Sewing();
            MakeStrong(run);
            run.Reroll();
            WinAndSkip(run);
            Assert.AreEqual(10, run.Meat);
        }

        // ---------- Thua ----------

        [Test]
        public void LosingNormalFights_MovesOnWithoutLoot_UntilThreeLosses()
        {
            var run = new Run(1);
            MakeWeak(run);
            Assert.IsFalse(Fight(run).Won);
            Assert.AreEqual(RunPhase.Path, run.Phase);
            Assert.AreEqual(2, run.FightNumber);
            Fight(run);
            run.SkipAbility();
            Fight(run);
            Assert.AreEqual(RunPhase.Lost, run.Phase);
        }

        [Test]
        public void Boss_IsRepeatedOnLoss()
        {
            var run = StrongRunAt(4);
            var encounter = run.Encounter;
            MakeWeak(run);
            Fight(run);
            Assert.AreEqual(4, run.FightNumber);
            Assert.AreEqual(1, run.Losses);
            Assert.AreSame(encounter, run.Encounter);
            Assert.AreEqual(RunPhase.Sewing, run.Phase);
        }

        // ---------- Khả năng ----------

        [Test]
        public void Abilities_AreOfferedAfterFights2_4_6_8_10()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var run = new Run(seed);
                MakeStrong(run);
                for (int fight = 1; fight <= 11; fight++)
                {
                    Fight(run);
                    run.SkipLoot();
                    Assert.AreEqual(fight % 2 == 0, run.Phase == RunPhase.Ability, $"trận {fight}");
                    if (run.Phase != RunPhase.Ability) continue;
                    Assert.AreEqual(3, run.AbilityOptions.Distinct().Count());
                    Assert.IsTrue(run.AbilityOptions.All(run.Abilities.CanTake), "không ra thẻ đã cấp 2");
                    Assert.IsTrue(run.AbilityOptions.Any(a => run.Squad.Any(a.Helps)), "ít nhất một thẻ hợp với bầy");
                    if (fight % 4 == 0) Assert.IsFalse(run.AbilityOptions.Any(a => a.Tier == AbilityTier.Common), "hạ trùm không ra thẻ Thường");
                    run.TakeAbility(run.AbilityOptions[0]);
                }
                Assert.AreEqual(5, run.Abilities.Owned.Sum(run.Abilities.LevelOf));
            }
        }

        [Test]
        public void SkippingAbility_GivesMeatForOneFightOnly()
        {
            var run = StrongRunAt(3);
            Assert.AreEqual(13, run.Meat);
            WinAndSkip(run);
            Assert.AreEqual(10, run.Meat);
        }

        [Test]
        public void AfterALoss_OnlyCommonAbilitiesAppear()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var run = StrongRunAt(2, seed);
                MakeWeak(run);
                Fight(run);
                Assert.AreEqual(RunPhase.Ability, run.Phase);
                Assert.IsTrue(run.AbilityOptions.All(a => a.Tier == AbilityTier.Common));
            }
        }

        [Test]
        public void AbilityReroll_ShowsNewCards_TwicePerRun()
        {
            var run = StrongRunAt(2);
            Fight(run);
            run.SkipLoot();
            var before = run.AbilityOptions.ToList();
            Assert.IsTrue(run.RerollAbilities());
            Assert.IsFalse(run.AbilityOptions.Any(before.Contains));
            Assert.IsTrue(run.RerollAbilities());
            Assert.IsFalse(run.RerollAbilities());
        }

        // ---------- Cơ thể khởi đầu ----------

        [Test]
        public void Bodies_ChangeTheStart()
        {
            var fire = Sewing(1, new RunSetup { Body = BodyCatalog.Firefighter });
            Assert.AreEqual(8, fire.Meat);
            Assert.AreEqual(1, fire.CountOf(PartCatalog.ArmBomb));
            Assert.AreEqual(4, new Run(1, new RunSetup { Body = BodyCatalog.BeastKeeper }).Shop.Count);
        }

        [Test]
        public void MadDoctor_HasThreeZombies_WithTwoArmsEach()
        {
            var run = Sewing(1, new RunSetup { Body = BodyCatalog.MadDoctor });
            Assert.IsTrue(run.Squad[0].IsOpen(SewSlot.Arm2));
            Assert.AreEqual(2, run.Squad[0].Arms.Count());
            Assert.AreEqual(4, run.Squad[0].MaxHp, "hai tay có sẵn thì không bị trừ máu như Đa chi");
            Assert.AreEqual(2, run.BuyZombie());
            Assert.IsFalse(run.CanBuyZombie);
            run.Unsew(0, SewSlot.Head);
            Assert.IsFalse(run.CanSew(5, SewSlot.Head, PartCatalog.HeadNormal), "không khâu được con thứ tư");
            Assert.IsTrue(run.CanSew(0, SewSlot.Head, PartCatalog.HeadNormal));
        }

        // ---------- Trận cuối ----------

        static readonly RunSetup WithFinal = new RunSetup { FinalUnlocked = true };

        [Test]
        public void FinalFight_OpensAfterTheScientist_AndLeadsToAnEnding()
        {
            var run = StrongRunAt(12, 1, WithFinal);
            Fight(run);
            Assert.AreEqual(13, run.FightNumber);
            Assert.IsTrue(run.Encounter.IsFinal);
            MakeStrong(run);
            CollectionAssert.AreEquivalent(run.Bosses.Take(2).Select(EnemyCatalog.MinionOf), run.Encounter.Slots.Where(e => e != null && e.IsMinion));

            Assert.IsTrue(Fight(run).Won);
            Assert.AreEqual(RunPhase.Ending, run.Phase);
            Assert.IsTrue(run.ChooseEnding(Ending.Overlord));
            Assert.AreEqual(RunPhase.Won, run.Phase);

            run.ReplayFinal();
            Assert.IsTrue(run.Encounter.IsFinal);
            Fight(run);
            Assert.IsTrue(run.ChooseEnding(Ending.Sacrifice));
        }

        [Test]
        public void LosingTheFinal_StillWinsTheRun()
        {
            var run = StrongRunAt(12, 1, WithFinal);
            Fight(run);
            MakeWeak(run);
            Fight(run);
            Assert.AreEqual(RunPhase.Won, run.Phase);
            Assert.IsTrue(run.LostFinal);
            Assert.IsFalse(run.CanReplayFinal);
        }

        [Test]
        public void Heart_FollowsTheZombieWhenSwapped()
        {
            var run = Sewing(1, new RunSetup { Powers = new List<HiddenPart> { HiddenPart.Heart } });
            run.SetHeart(0);
            run.Swap(0, 4);
            Assert.AreEqual(4, run.HeartSlot);
            var without = Sewing();
            without.SetHeart(0);
            Assert.AreEqual(-1, without.HeartSlot);
        }

        // ---------- Tiến trình giữa các run ----------

        static List<string> Play(Run run, Profile profile)
        {
            if (run.Phase == RunPhase.Path) run.Go(0);
            var encounter = run.Encounter;
            var report = run.Fight();
            var news = profile.Record(run, encounter, report);
            run.SkipLoot();
            run.SkipAbility();
            return news;
        }

        [Test]
        public void WinningARun_UnlocksBodiesAndTheFinal()
        {
            var profile = new Profile();
            Assert.AreEqual(1, profile.OfferBodies(new System.Random(1)).Count);
            var setup = profile.SetupFor(BodyCatalog.GraveDigger);
            Assert.IsTrue(setup.FixedBosses);
            Assert.IsFalse(setup.FinalUnlocked);

            var run = new Run(1, setup);
            MakeStrong(run);
            while (run.Phase != RunPhase.Won)
            {
                MakeStrong(run);
                Play(run, profile);
            }
            Assert.AreEqual(1, profile.Wins);
            Assert.AreEqual(1, profile.RunsFinished);
            foreach (var body in new[] { BodyCatalog.Firefighter, BodyCatalog.MadDoctor, BodyCatalog.BeastKeeper }) Assert.IsTrue(profile.IsUnlocked(body));
            Assert.IsFalse(profile.IsUnlocked(BodyCatalog.Boxer));
            Assert.AreEqual(2, profile.OfferBodies(new System.Random(1)).Count);

            setup = profile.SetupFor(BodyCatalog.Firefighter);
            Assert.IsTrue(setup.FinalUnlocked);
            Assert.IsFalse(setup.FixedBosses);
            CollectionAssert.AreEqual(new[] { "Cảnh sát trưởng", "Xe bọc thép" }, setup.AvoidBosses);
            run = new Run(2, setup);
            MakeStrong(run);
            while (run.Phase != RunPhase.Ending)
            {
                MakeStrong(run);
                Play(run, profile);
            }
            Assert.IsTrue(profile.IsUnlocked(BodyCatalog.Boxer));
            Assert.AreEqual(2, profile.Wins, "trận cuối không tính thêm một lần thắng");
        }

        [Test]
        public void LosingARun_IsCounted_ButKeepsParts()
        {
            var profile = new Profile { Parts = { HiddenPart.Heart.ToString() } };
            var run = new Run(1, profile.SetupFor(BodyCatalog.GraveDigger));
            MakeWeak(run);
            while (run.Phase != RunPhase.Lost) Play(run, profile);
            Assert.AreEqual(1, profile.RunsFinished);
            Assert.AreEqual(0, profile.Wins);
            Assert.IsTrue(profile.SetupFor(BodyCatalog.GraveDigger).Powers.Contains(HiddenPart.Heart));
        }

        [Test]
        public void HiddenParts_NeedTheirOwnCondition()
        {
            var random = new System.Random(1);
            var first = Encounter.ForBoss(EnemyCatalog.PoliceChief, 1, random);
            Assert.AreEqual(HiddenPart.LeftLeg, HiddenParts.FoundIn(first, new BattleReport { Won = true, Rounds = 5 }));
            Assert.IsNull(HiddenParts.FoundIn(first, new BattleReport { Won = true, Rounds = 6 }));
            Assert.IsNull(HiddenParts.FoundIn(first, new BattleReport { Won = false, Rounds = 2 }));

            var second = Encounter.ForBoss(EnemyCatalog.ArmoredTruck, 2, random);
            var truck = new Fighter { Enemy = EnemyCatalog.ArmoredTruck, Side = Side.Enemy };
            var report = new BattleReport { Won = true, Fighters = new List<Fighter> { truck } };
            Assert.AreEqual(HiddenPart.RightLeg, HiddenParts.FoundIn(second, report));
            truck.KilledByStrike = true;
            Assert.IsNull(HiddenParts.FoundIn(second, report));

            var third = Encounter.ForBoss(EnemyCatalog.ScientistGas, 3, random);
            report.Fighters = Enumerable.Range(0, 4).Select(_ => new Fighter { Side = Side.Player }).ToList();
            Assert.AreEqual(HiddenPart.Heart, HiddenParts.FoundIn(third, report));
            report.Fighters.Add(new Fighter { Side = Side.Player });
            Assert.IsNull(HiddenParts.FoundIn(third, report));
        }
    }
}
