using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;
using UnityEngine;

namespace KeKhauXac.Tests
{
    /// <summary>Lưu run đang dở. Bản lưu đi qua JSON thật, giống như khi ghi ra file.</summary>
    public class RunSaveTests
    {
        static string Json(Run run) => JsonUtility.ToJson(run.Save());
        static Run Reload(string json) => Run.Load(JsonUtility.FromJson<RunSave>(json));

        /// <summary>Một bước chơi bừa. Cùng bộ số ngẫu nhiên thì làm cùng một việc.</summary>
        static void Step(Run run, System.Random random)
        {
            switch (run.Phase)
            {
                case RunPhase.Path:
                    run.ChoosePath(random.Next(run.Paths.Count));
                    break;
                case RunPhase.Event:
                    var choice = run.Event.Choices[random.Next(run.Event.Choices.Length)];
                    if (run.EventResult == "") run.Choose(choice, random.Next(run.Squad.Length));
                    else run.LeaveEvent();
                    break;
                case RunPhase.Sewing:
                    run.Buy(random.Next(run.Shop.Count));
                    if (random.Next(3) == 0) run.Reroll();
                    if (random.Next(3) == 0) run.BuyZombie();
                    if (random.Next(4) == 0) run.Evade();
                    foreach (var piece in run.Stash)
                    {
                        run.Merge(piece.Part);
                        int index = random.Next(run.Squad.Length);
                        if (!run.Squad[index].IsEmpty && run.Squad[index].BestSlotFor(piece.Part) is SewSlot slot) run.Sew(index, slot, piece);
                    }
                    run.Repair(0, SewSlot.Arm);
                    run.SetHeart(random.Next(run.Squad.Length));
                    if (run.FightProblem == null) run.Fight();
                    break;
                case RunPhase.Loot:
                    run.TakeLoot(random.Next(2) == 0 && run.PartPicksLeft > 0 || run.GenePicksLeft == 0 ? run.LootParts[0] : run.LootGenes[0]);
                    break;
                case RunPhase.Ability:
                    if (random.Next(3) == 0) run.RerollAbilities();
                    run.TakeAbility(run.AbilityOptions[random.Next(run.AbilityOptions.Count)]);
                    break;
                case RunPhase.Ending:
                    run.ChooseEnding(Ending.Overlord);
                    break;
            }
        }

        [Test]
        public void ReloadingAfterEveryStep_ChangesNothing()
        {
            int steps = 0, late = 0, events = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                var setup = new RunSetup
                {
                    Body = BodyCatalog.All[seed % BodyCatalog.All.Count], Powers = HiddenParts.All.ToList(), FinalUnlocked = true, Locked = seed % 2 == 0 ? new System.Collections.Generic.List<string>() : new Profile().SetupFor(BodyCatalog.GraveDigger).Locked
                };
                Run straight = new Run(seed, setup), reloaded = new Run(seed, setup);
                System.Random a = new System.Random(seed), b = new System.Random(seed);
                for (int i = 0; i < 200 && straight.Phase != RunPhase.Won && straight.Phase != RunPhase.Lost; i++, steps++)
                {
                    reloaded = Reload(Json(reloaded));
                    Assert.IsNotNull(reloaded, $"seed {seed} bước {i}");
                    if (straight.Phase == RunPhase.Event) events++;
                    Step(straight, a);
                    Step(reloaded, b);
                    Assert.AreEqual(Json(straight), Json(reloaded), $"seed {seed} bước {i}");
                }
                if (straight.FightNumber > 4) late++;
            }
            Assert.Greater(events, 10, "phải lưu mở được cả khi đang ở sự kiện");
            Assert.Greater(steps, 400);
            Assert.Greater(late, 5, "phải có run đi qua được trùm đầu");
        }

        [Test]
        public void EvolvedAbilityAndOddPartsSurvive()
        {
            var run = new Run(3);
            run.Go(0);
            run.Abilities.Add(AbilityCatalog.Hunger);
            run.Abilities.Add(AbilityCatalog.Hunger);
            run.Squad[0].Sew(SewSlot.Gene1, PartCatalog.GeneTwoBrains);
            run.Squad[0].Sew(SewSlot.Brain2, PartCatalog.BrainHound);
            run.Squad[0].Wear(SewSlot.Arm, 1);
            run.Fight();
            Assert.IsTrue(run.Abilities.IsEvolved(AbilityCatalog.Hunger));
            var back = Reload(Json(run));
            Assert.IsTrue(back.Abilities.IsEvolved(AbilityCatalog.Hunger));
            Assert.AreEqual(PartCatalog.BrainHound, back.Squad[0][SewSlot.Brain2]);
            Assert.AreEqual(run.Squad[0].DurabilityOf(SewSlot.Arm), back.Squad[0].DurabilityOf(SewSlot.Arm));
        }

        [Test]
        public void NoSaveOrBrokenSave_LoadsNothing()
        {
            Assert.IsNull(Run.Load(null));
            Assert.IsNull(Run.Load(new Profile().SavedRun));
            Assert.IsNull(Run.Load(new RunSave { Version = RunSave.CurrentVersion }));
            var save = new Run(1).Save();
            save.Shop[0] = "khong_co";
            Assert.IsNull(Run.Load(save));
            save = new Run(1).Save();
            save.Version++;
            Assert.IsNull(Run.Load(save));
        }

        [Test]
        public void EveryEnemyCanBeFoundByItsKey()
        {
            foreach (var boss in EnemyCatalog.FirstBosses.Concat(EnemyCatalog.SecondBosses).Concat(EnemyCatalog.Scientists).Append(EnemyCatalog.FinalScientist))
                Assert.AreSame(boss, EnemyCatalog.Find(boss.Key));
            foreach (var part in PartCatalog.All) Assert.AreSame(part, PartCatalog.Find(part.Id));
            Assert.AreEqual(PartCatalog.All.Count, PartCatalog.All.Select(p => p.Id).Distinct().Count());
        }
    }
}