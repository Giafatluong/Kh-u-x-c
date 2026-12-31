using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;
using UnityEngine;

namespace KeKhauXac.Tests
{
    public class UnlockTests
    {
        [Test]
        public void RemovedGene_GivesItsDnaBackOnce()
        {
            var profile = new Profile { HasDna = true, Dna = 2 };
            profile.UnlockedParts.Add("gene_four_legs");
            profile.UnlockedParts.Add(PartCatalog.HeadWolf.Id);
            Assert.AreEqual(2 + Unlocks.GenePrice, profile.Prepare().Dna);
            Assert.AreEqual(2 + Unlocks.GenePrice, profile.Prepare().Dna);
            CollectionAssert.AreEqual(new[] { PartCatalog.HeadWolf.Id }, profile.UnlockedParts);
        }

        [Test]
        public void NewPlayer_NeverMeetsLockedParts()
        {
            var profile = new Profile().Prepare();
            Assert.AreEqual(PartCatalog.All.Count - Unlocks.Locked.Length, PartCatalog.All.Count(profile.IsOpen));
            Assert.AreEqual(Unlocks.Locked.Length, Unlocks.Locked.Distinct().Count());
            foreach (var body in BodyCatalog.All) Assert.IsTrue(body.StartPart == null || profile.IsOpen(body.StartPart), body.Name);
            foreach (var enemy in Codex.Droppers) Assert.IsTrue(enemy.Drops.Any(profile.IsOpen), enemy.Name);
            for (int seed = 0; seed < 60; seed++)
            {
                var run = new Run(seed, profile.SetupFor(BodyCatalog.All[seed % BodyCatalog.All.Count]));
                for (int fight = 1; fight < 12 && run.Phase != RunPhase.Won && run.Phase != RunPhase.Lost; fight++)
                {
                    if (run.Phase == RunPhase.Path && !run.ChoosePath(run.Paths.Count - 1)) break;
                    // Sự kiện Phòng mẫu vật mở khóa thật, nên không tính.
                    if (run.Phase == RunPhase.Event) { run.Choose(run.Event.Choices.Last()); run.LeaveEvent(); }
                    for (int i = 0; i < 3; i++, run.Reroll()) Assert.IsTrue(run.Shop.Where(p => p != null).All(profile.IsOpen));
                    Assert.IsTrue(run.DropsOf(run.Encounter).All(profile.IsOpen));
                    for (int i = 0; i < 6; i++) run.Squad[i] = new ZombieBuild(PartCatalog.HeadSoldier, PartCatalog.TorsoFat.Upgraded, PartCatalog.ArmBomb.Upgraded);
                    run.Fight();
                    if (run.Phase == RunPhase.Loot) Assert.IsTrue(run.LootParts.Concat(run.LootGenes).All(profile.IsOpen));
                    if (run.Phase == RunPhase.Loot) Assert.Greater(run.LootParts.Count, 2);
                    run.SkipLoot();
                    run.SkipAbility();
                }
            }
        }

        [Test]
        public void WinsGiveDna_AndDnaOpensPartsForTheNextRun()
        {
            var profile = new Profile().Prepare();
            var run = new Run(1, profile.SetupFor(BodyCatalog.GraveDigger));
            for (int i = 0; i < 6; i++) run.Squad[i] = new ZombieBuild(PartCatalog.HeadSoldier, PartCatalog.TorsoFat, PartCatalog.ArmBomb);
            while (run.FightNumber <= 4 && run.Phase != RunPhase.Lost)
            {
                if (run.Phase == RunPhase.Path) run.Go(0);
                var encounter = run.Encounter;
                int before = profile.Dna;
                var report = run.Fight();
                profile.Record(run, encounter, report);
                Assert.AreEqual(!report.Won ? 0 : encounter.IsBoss ? 3 : 1, profile.Dna - before);
                run.SkipLoot();
                run.SkipAbility();
            }
            Assert.Greater(run.Dna, 0);

            profile.Dna = 5;
            Assert.IsFalse(profile.Unlock(PartCatalog.GeneSplit), "gen giá 6");
            Assert.IsFalse(profile.Unlock(PartCatalog.ArmClaw), "có sẵn rồi");
            Assert.IsTrue(profile.Unlock(PartCatalog.HeadWolf));
            Assert.AreEqual(1, profile.Dna);
            Assert.IsFalse(profile.Unlock(PartCatalog.HeadWolf));
            Assert.IsTrue(profile.IsOpen(PartCatalog.HeadWolf.Upgraded));
            CollectionAssert.DoesNotContain(profile.SetupFor(BodyCatalog.GraveDigger).Locked, PartCatalog.HeadWolf.Id);
            Assert.IsTrue(JsonUtility.FromJson<Profile>(JsonUtility.ToJson(profile)).Prepare().IsOpen(PartCatalog.HeadWolf));
        }

        [Test]
        public void OldProfile_KeepsEverythingItHadSeen_Once()
        {
            var old = JsonUtility.FromJson<Profile>("{\"Wins\":1,\"SeenParts\":[\"brain_soldier\",\"gene_split\",\"arm_bomb\"]}").Prepare();
            Assert.IsTrue(old.IsOpen(PartCatalog.BrainSoldier) && old.IsOpen(PartCatalog.GeneSplit));
            Assert.IsFalse(old.IsOpen(PartCatalog.HeadWolf));
            Assert.AreEqual(2, old.UnlockedParts.Count);
            old.Discover(new[] { PartCatalog.HeadWolf });
            Assert.IsFalse(old.Prepare().IsOpen(PartCatalog.HeadWolf), "chỉ chuyển một lần");
        }

        [Test]
        public void ReplayingTheFinal_GivesNoDna()
        {
            var run = new Run(1, new RunSetup { FinalUnlocked = true });
            while (run.Phase != RunPhase.Ending)
            {
                for (int i = 0; i < 6; i++) run.Squad[i] = Strong();
                if (run.Phase == RunPhase.Path) run.Go(0);
                Assert.IsTrue(run.Fight().Won);
                run.SkipLoot();
                run.SkipAbility();
            }
            Assert.AreEqual(9 + 4 * 3, run.Dna);
            run.ChooseEnding(Ending.Overlord);
            run.ReplayFinal();
            run = Run.Load(run.Save());
            Assert.IsTrue(run.Fight().Won);
            Assert.AreEqual(21, run.Dna);
            Assert.AreEqual(0, run.LastDna);
        }

        static ZombieBuild Strong()
        {
            var strong = new ZombieBuild(PartCatalog.HeadSoldier, PartCatalog.TorsoFat, PartCatalog.ArmBomb);
            strong.Sew(SewSlot.Gene1, PartCatalog.GeneExtraArm);
            strong.Sew(SewSlot.Gene2, PartCatalog.GeneGiant);
            strong.Sew(SewSlot.Arm2, PartCatalog.ArmGun);
            strong.Sew(SewSlot.Leg, PartCatalog.LegPillar);
            return strong;
        }
    }
}