using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    static class RunSteps
    {
        /// <summary>Chọn đường rồi vào thẳng bàn khâu. Gặp sự kiện thì lấy lựa chọn cuối, là cách ít đổi nhất.</summary>
        public static bool Go(this Run run, int path)
        {
            if (!run.ChoosePath(path)) return false;
            if (run.Phase != RunPhase.Event) return true;
            Assert.IsTrue(run.Choose(run.Event.Choices.Last()), run.Encounter.Event.Name);
            run.LeaveEvent();
            return true;
        }
    }

    public class EventTests
    {
        /// <summary>Các run đang đứng ở sự kiện này, mỗi run một seed. Thua trận 1 rồi sang trận 2.</summary>
        static IEnumerable<Run> RunsAt(EventDef wanted, RunSetup setup = null)
        {
            for (int seed = 0; seed < 600; seed++)
            {
                var run = new Run(seed, setup);
                run.ChoosePath(0);
                run.Fight();
                run.SkipLoot();
                int index = run.Paths.ToList().FindIndex(p => p.Event == wanted);
                if (index < 0) continue;
                run.ChoosePath(index);
                yield return run;
            }
        }

        static int PartsOwned(Run run) => run.Stash.Sum(run.CountOf);

        [Test]
        public void EventsAppear_ButNotInFightOne_NorInHardOrBossFights()
        {
            int with = 0, total = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var run = new Run(seed);
                Assert.IsTrue(run.Paths.All(p => p.Event == null), "trận 1 không có sự kiện");
                run.ChoosePath(0);
                run.Fight();
                run.SkipLoot();
                Assert.LessOrEqual(run.Paths.Count(p => p.Event != null), 1);
                Assert.IsTrue(run.Paths.All(p => p.Event == null || !p.IsHard));
                total++;
                if (run.Paths.Any(p => p.Event != null)) with++;
            }
            Assert.That(100.0 * with / total, Is.InRange(28, 52), "khoảng 40%");
        }

        [Test]
        public void EveryChoiceOfEveryEvent_CanBeMade_AndLeadsToSewing()
        {
            foreach (var gameEvent in EventCatalog.All.Where(e => e != EventCatalog.Specimens && e != EventCatalog.Friend))
                foreach (var choice in gameEvent.Choices)
                {
                    int tried = 0;
                    foreach (var run in RunsAt(gameEvent).Take(8))
                    {
                        Assert.AreEqual(RunPhase.Event, run.Phase);
                        run.LeaveEvent();
                        Assert.AreEqual(RunPhase.Event, run.Phase, "chưa chọn thì chưa đi được");
                        int meat = run.Meat;
                        Assert.IsTrue(run.Choose(choice, choice.NeedsZombie ? 0 : -1), choice.Text);
                        Assert.IsNotEmpty(run.EventResult);
                        Assert.GreaterOrEqual(run.Meat, meat - choice.Meat);
                        Assert.IsFalse(run.Choose(choice, 1), "chỉ chọn một lần");
                        run.LeaveEvent();
                        Assert.AreEqual(RunPhase.Sewing, run.Phase);
                        Assert.IsNull(run.FightProblem);
                        run.Fight();
                        tried++;
                    }
                    Assert.Greater(tried, 0, gameEvent.Name);
                }
        }

        [Test]
        public void Sacrifice_TakesTheZombie_AndGivesALevelTwoPart()
        {
            var run = RunsAt(EventCatalog.Table).First();
            int before = PartsOwned(run);
            Assert.IsTrue(run.Choose(EventCatalog.Table.Choices[0], 1));
            Assert.IsTrue(run.Squad[1].IsEmpty);
            Assert.AreEqual(before + 1, PartsOwned(run));
            Assert.IsTrue(run.Stash.Any(p => PartCatalog.All.Any(x => x.Upgraded == p.Part)));
        }

        [Test]
        public void Sacrifice_NeedsAnotherZombieLeft()
        {
            var run = RunsAt(EventCatalog.Table).First();
            run.Squad[1] = new ZombieBuild();
            var choice = EventCatalog.Table.Choices[0];
            Assert.IsFalse(run.CanChoose(choice));
            Assert.IsFalse(run.Choose(choice, 0));
            Assert.IsFalse(run.Choose(choice, 5), "ô trống");
            Assert.IsFalse(run.Choose(EventCatalog.Blood.Choices[1]), "lựa chọn của sự kiện khác");
            Assert.IsTrue(run.Choose(EventCatalog.Table.Choices.Last()));
        }

        [Test]
        public void Dealer_NeedsEnoughMeat()
        {
            var run = RunsAt(EventCatalog.Dealer).First();
            Assert.IsTrue(run.Choose(EventCatalog.Dealer.Choices[1]));
            Assert.AreEqual(3, run.Meat);
            Assert.IsTrue(run.Stash.Any(p => p.Part.Kind == PartKind.Gene));
            var poor = RunsAt(EventCatalog.Dealer, new RunSetup { Body = BodyCatalog.All.OrderBy(b => b.Meat).First() }).First();
            Assert.AreEqual(poor.Meat >= 7, poor.CanChoose(EventCatalog.Dealer.Choices[1]));
        }

        [Test]
        public void NoisyChoices_GiveTheEnemiesMoreHp()
        {
            var run = RunsAt(EventCatalog.Ambulance).First();
            int bonus = run.Encounter.BonusHp;
            Assert.IsTrue(run.Choose(EventCatalog.Ambulance.Choices[0]));
            Assert.AreEqual(bonus + 3, run.Encounter.BonusHp);
            Assert.IsTrue(run.Stash.Count(p => EventCatalog.MedicalParts.Contains(p.Part.Base)) > 0);
            run.LeaveEvent();
            var expected = run.Encounter.Slots.Where(e => e != null).Select(e => e.Hp + bonus + 3).OrderBy(x => x).ToList();
            var actual = run.Fight().Fighters.Where(f => f.Side == Side.Enemy && !f.Summoned).Select(f => f.MaxHp).OrderBy(x => x).ToList();
            CollectionAssert.AreEqual(expected, actual);
        }

        [Test]
        public void Power_HealsAndUpgrades_OrWearsEverything()
        {
            bool good = false, bad = false;
            foreach (var run in RunsAt(EventCatalog.Power))
            {
                var old = run.Squad[0].Clone();
                Assert.IsTrue(run.Choose(EventCatalog.Power.Choices[0], 0));
                var zombie = run.Squad[0];
                if (zombie.IsWorn(SewSlot.Head))
                {
                    bad = true;
                    Assert.AreEqual(old.DurabilityOf(SewSlot.Arm) - 1, zombie.DurabilityOf(SewSlot.Arm));
                }
                else
                {
                    good = true;
                    Assert.AreEqual(1, ZombieBuild.AllSlots.Count(s => zombie[s] != old[s]));
                    Assert.IsFalse(ZombieBuild.AllSlots.Any(zombie.IsWorn));
                }
            }
            Assert.IsTrue(good && bad);
        }

        [Test]
        public void LeftArm_IsFoundBySacrificing_AndSparesOneDeadZombie()
        {
            var profile = new Profile();
            var run = new Run(1);
            Assert.IsEmpty(profile.Record(run, EventCatalog.Table.Choices[1]));
            Assert.AreEqual(1, profile.Record(run, EventCatalog.Table.Choices[0]).Count(n => n.Contains("Tay trái")));
            Assert.IsEmpty(profile.Record(run, EventCatalog.Blood.Choices[0]), "chỉ tìm được một lần");
            Assert.IsTrue(profile.SetupFor(BodyCatalog.GraveDigger).Powers.Contains(HiddenPart.LeftArm));
            Assert.AreEqual(2, WornAfterLosing(new RunSetup()));
            Assert.AreEqual(1, WornAfterLosing(profile.SetupFor(BodyCatalog.GraveDigger)));
        }

        [Test]
        public void Friend_ComesOnlyAfterTheSurvivorWasFreed()
        {
            Assert.IsEmpty(RunsAt(EventCatalog.Friend).Take(1));
            int met = 0;
            foreach (var run in RunsAt(EventCatalog.Survivor))
            {
                run.Choose(EventCatalog.Survivor.Choices[1]);
                run.LeaveEvent();
                run.Fight();
                run.SkipLoot();
                run.SkipAbility();
                int index = run.Phase == RunPhase.Path ? run.Paths.ToList().FindIndex(p => p.Event == EventCatalog.Friend) : -1;
                if (index < 0) continue;
                met++;
                run.ChoosePath(index);
                foreach (var slot in ZombieBuild.AllSlots) run.Squad[0].Wear(slot, 1);
                int bonus = run.Encounter.BonusHp;
                Assert.IsTrue(run.Choose(EventCatalog.Friend.Choices[met % 2]));
                if (met % 2 == 0) Assert.IsFalse(ZombieBuild.AllSlots.Any(run.Squad[0].IsWorn));
                else Assert.AreEqual(bonus - 2, run.Encounter.BonusHp);
                run.LeaveEvent();
                Assert.IsTrue(run.Fight().Fighters.All(f => f.MaxHp > 0));
            }
            Assert.Greater(met, 1);
        }

        [Test]
        public void Specimens_UnlockAPartForGood()
        {
            Assert.IsEmpty(RunsAt(EventCatalog.Specimens).Take(1), "không còn gì bị khóa thì không gặp");
            var profile = new Profile();
            foreach (var run in RunsAt(EventCatalog.Specimens, profile.SetupFor(BodyCatalog.GraveDigger)).Take(1))
            {
                Assert.IsTrue(run.Choose(EventCatalog.Specimens.Choices[0]));
                var part = run.LastUnlock;
                Assert.IsFalse(profile.IsOpen(part));
                Assert.AreEqual(1, run.CountOf(part));
                Assert.AreEqual(1, profile.Record(run, EventCatalog.Specimens.Choices[0]).Count);
                Assert.IsTrue(profile.IsOpen(part));
                Assert.AreEqual(0, profile.Dna);
                Assert.AreEqual(Unlocks.Locked.Length - 1, profile.SetupFor(BodyCatalog.GraveDigger).Locked.Count);
                return;
            }
            Assert.Fail("không gặp Phòng mẫu vật");
        }

        [Test]
        public void Tape_GivesDna()
        {
            var profile = new Profile();
            var run = RunsAt(EventCatalog.Tape).First();
            int before = run.Dna;
            Assert.IsTrue(run.Choose(EventCatalog.Tape.Choices[0]));
            profile.Record(run, EventCatalog.Tape.Choices[0]);
            Assert.AreEqual(3, profile.Dna);
            Assert.AreEqual(before + 3, run.Dna);
        }

        /// <summary>Số độ bền mất khi hai con yếu cùng chết.</summary>
        static int WornAfterLosing(RunSetup setup)
        {
            var run = new Run(1, setup);
            for (int i = 0; i < 2; i++) run.Squad[i] = new ZombieBuild(PartCatalog.HeadNurse, PartCatalog.TorsoThin, PartCatalog.ArmBomb);
            run.ChoosePath(0);
            Assert.IsFalse(run.Fight().Won);
            return run.Squad.Sum(z => ZombieBuild.AllSlots.Count(z.IsWorn));
        }
    }
}