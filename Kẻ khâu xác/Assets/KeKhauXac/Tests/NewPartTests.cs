using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    /// <summary>Các đầu, thân, tay, chân, gen thêm ở đợt 8, bốn tiến hóa và ba khả năng cuối.</summary>
    public class NewPartTests
    {
        static ZombieBuild Build(PartDef head, PartDef torso, PartDef arm, params PartDef[] extra)
        {
            var build = new ZombieBuild(head, torso, arm);
            foreach (var part in extra) build.Sew(build.BestSlotFor(part).Value, part);
            return build;
        }

        static ZombieBuild Bait() => ZombieBuild.Bait();
        static ZombieBuild Fat(PartDef head, PartDef arm, params PartDef[] extra) => Build(head, PartCatalog.TorsoFat, arm, extra);
        static EnemyDef Foe(int hp, int damage = 1, StrikeTarget target = StrikeTarget.FrontOne) => new EnemyDef("Địch", hp, new Strike(target, damage));

        static BattleReport Fight(ZombieBuild[] squad, params EnemyDef[] enemies) => Battle.Run(squad, enemies, 1);

        static BattleReport Fight(AbilitySet abilities, ZombieBuild[] squad, params EnemyDef[] enemies) => Battle.Run(squad, enemies, 1, abilities);

        static List<BattleEvent> Of(BattleReport report, BattleEventType type) => report.Events.Where(e => e.Type == type).ToList();
        static List<BattleEvent> Hits(BattleReport report, Side by) => Of(report, BattleEventType.Hit).Where(e => e.Actor.Side == by).ToList();

        static AbilitySet Evolved(AbilityDef ability)
        {
            var set = new AbilitySet(ability, ability);
            set.Evolve(ability);
            return set;
        }

        // ---------- Đầu ----------

        [Test]
        public void HoodedHead_StrikesWhenItDies()
        {
            var report = Fight(new[] { Build(PartCatalog.HeadHooded, PartCatalog.TorsoThin, PartCatalog.ArmGun), Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw) }, Foe(20, 5));
            var dead = report.Fighters.Single(f => f.Triggers.Contains(Trigger.OnDeath));
            Assert.AreEqual(1, dead.Activations);
            Assert.AreEqual(3, dead.DamageDealt);
            Assert.IsFalse(dead.Alive);
        }

        [Test]
        public void WolfHead_StrikesWhenAnEnemyDies()
        {
            var report = Fight(new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw), Fat(PartCatalog.HeadWolf, PartCatalog.ArmClaw) }, Foe(2), Foe(2));
            Assert.IsTrue(report.Won);
            Assert.AreEqual(1, report.Rounds);
            Assert.AreEqual(1, report.Fighters.Single(f => f.Triggers.Contains(Trigger.OnEnemyDeath)).Activations);
        }

        [Test]
        public void DoctorHead_StrikesWhenAnAllyIsHealed_NotWhenItIs()
        {
            var medic = Build(PartCatalog.HeadNormal, PartCatalog.TorsoMedic, PartCatalog.ArmClaw);
            var doctor = Fat(PartCatalog.HeadDoctor, PartCatalog.ArmClaw);
            var report = Fight(new[] { medic, doctor }, Foe(30));
            int heals = Of(report, BattleEventType.Heal).Count(e => e.Amount > 0 && e.Target.Slot == 0);
            Assert.Greater(heals, 0);
            Assert.AreEqual(heals, report.Fighters.Single(f => f.Triggers.Contains(Trigger.OnAllyHealed)).Activations);
        }

        // ---------- Thân ----------

        [Test]
        public void BeastTorso_AddsOneDamage()
        {
            Assert.AreEqual(3, Hits(Fight(new[] { Build(PartCatalog.HeadNormal, PartCatalog.TorsoBeast, PartCatalog.ArmClaw) }, Foe(20)), Side.Player)[0].Amount);
        }

        [Test]
        public void SoldierTorso_TakesHitsForTheOneBehind_ButNotHeals()
        {
            var guard = Build(PartCatalog.HeadNormal, PartCatalog.TorsoSoldier, PartCatalog.ArmClaw);
            var report = Fight(new[] { guard, null, null, Bait() }, Foe(20, 1, StrikeTarget.BackOne));
            Assert.AreEqual(0, Hits(report, Side.Enemy)[0].Target.StartSlot);

            // Đòn hồi máu của Y tá vẫn tới đúng con phía sau.
            var healer = Fat(PartCatalog.HeadNormal, PartCatalog.ArmSyringe);
            report = Fight(new[] { guard.Clone(), healer, null, Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw) },
                Foe(40, 3, StrikeTarget.Healthiest));
            Assert.IsTrue(Of(report, BattleEventType.Heal).All(e => e.Target != e.Actor));
        }

        [Test]
        public void RottingTorso_HurtsItsKiller()
        {
            var report = Fight(new[] { Build(PartCatalog.HeadNurse, PartCatalog.TorsoRotting, PartCatalog.ArmClaw), Fat(PartCatalog.HeadNurse, PartCatalog.ArmClaw) }, Foe(30, 5));
            Assert.AreEqual(2, Of(report, BattleEventType.Fatigue).First(e => e.Target.Side == Side.Enemy).Amount);
        }

        // ---------- Tay ----------

        [Test]
        public void RotArm_BleedStacks()
        {
            var report = Fight(new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmRot) }, Foe(30));
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, Of(report, BattleEventType.Fatigue).Where(e => e.Target.Side == Side.Enemy).Take(3).Select(e => e.Amount));
        }

        [Test]
        public void HookArm_PullsBackEnemyToTheFront_OrSwaps()
        {
            var squad = new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmHook) };
            var free = Fight(squad, Foe(20), null, null, null, Foe(20), null);
            Assert.AreEqual(1, Of(free, BattleEventType.Move)[0].Amount);

            var full = Fight(squad, Foe(20), Foe(20), Foe(20), Foe(21), null, null);
            var moves = Of(full, BattleEventType.Move);
            Assert.AreEqual(21, moves[0].Target.MaxHp);
            Assert.AreEqual(0, moves[0].Amount);
            Assert.AreEqual(3, moves[1].Amount);
            Assert.AreEqual(moves[0].Group, moves[1].Group);
        }

        [Test]
        public void DiggerArm_CallsBaitsUntilTheFieldIsFull()
        {
            var report = Fight(new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmDigger) }, Foe(60, 0));
            var called = Of(report, BattleEventType.Summon);
            Assert.AreEqual("Zombie mồi", called[0].Target.Name);
            Assert.AreEqual(2, called[0].Target.MaxHp);
            Assert.AreEqual(5, called.Count);
            Assert.AreEqual(3, Fight(new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmDigger.Upgraded) }, Foe(60, 0)).Fighters.First(f => f.Summoned).MaxHp);
        }

        // ---------- Chân ----------

        [Test]
        public void CentipedeLeg_StrikesTwiceInTheFirstRoundOnly()
        {
            var events = Of(Fight(new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.LegCentipede) }, Foe(30)), BattleEventType.Activate).Where(e => e.Actor.Side == Side.Player).ToList();
            Assert.AreEqual(2, events.Count(e => e.Round == 1));
            Assert.AreEqual(1, events.Count(e => e.Round == 2));
        }

        [Test]
        public void SpringLeg_JumpsBackAndForth_ButNotOntoAnAlly()
        {
            var jumper = Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.LegSpring);
            CollectionAssert.AreEqual(new[] { 3, 0 }, Of(Fight(new[] { jumper }, Foe(30)), BattleEventType.Move).Take(2).Select(e => e.Amount));
            Assert.IsEmpty(Of(Fight(new[] { jumper, null, null, Fat(PartCatalog.HeadNurse, PartCatalog.ArmClaw) }, Foe(6)), BattleEventType.Move));
        }

        // ---------- Gen ----------

        [Test]
        public void Split_LeavesTwoBaits_AndWeakensStrikes()
        {
            var report = Fight(new[] { Build(PartCatalog.HeadNormal, PartCatalog.TorsoThin, PartCatalog.ArmGun, PartCatalog.GeneSplit) }, Foe(20, 5));
            Assert.AreEqual(2, Hits(report, Side.Player)[0].Amount);
            Assert.AreEqual(2, Of(report, BattleEventType.Summon).Count);
            Assert.IsFalse(report.Fighters.Any(f => f.Summoned && f.Slot > 1));
        }

        [Test]
        public void Parasite_HealsByDamage_AndBleeds()
        {
            var report = Fight(new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.GeneParasite) }, Foe(30, 3));
            Assert.AreEqual(1, Of(report, BattleEventType.Fatigue)[0].Amount);
            // Vòng 1 mất 3 vì đòn và 1 vì tật, vòng 2 cào 2 thì hồi 2.
            Assert.AreEqual(2, Of(report, BattleEventType.Heal)[0].Amount);
        }

        [Test]
        public void Hybrid_CountsForEveryFamily_AndCannotBeHealed()
        {
            var hybrid = Build(PartCatalog.HeadNormal, PartCatalog.TorsoMedic, PartCatalog.ArmClaw, PartCatalog.GeneHybrid);
            foreach (var family in Families.All) Assert.AreEqual(family == Family.Medic ? 2 : 1, hybrid.CountOf(family), family.ToString());
            Assert.IsEmpty(Of(Fight(new[] { hybrid }, Foe(20)), BattleEventType.Heal));
        }

        [Test]
        public void Unstable_ChangesHeadForTheFight_AndAddsTwoDamage()
        {
            var build = Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.GeneUnstable);
            Assert.AreEqual(4, build.StrikesWith(AbilitySet.None)[0].Amount);
            var changed = Of(Fight(new[] { build }, Foe(5)), BattleEventType.HeadChange).Single().Target;
            Assert.AreNotEqual(PartCatalog.HeadNormal, changed.Build[SewSlot.Head]);
            Assert.AreEqual(PartCatalog.HeadNormal, build[SewSlot.Head], "trận đấu không được đổi zombie của người chơi");
        }

        [Test]
        public void TwoBrains_HitBothTargets()
        {
            var build = Fat(PartCatalog.HeadNormal, PartCatalog.ArmGun, PartCatalog.GeneTwoBrains, PartCatalog.BrainHound, PartCatalog.BrainButcher);
            Assert.AreEqual(PartCatalog.BrainButcher, build[SewSlot.Brain2]);
            var hits = Hits(Fight(new[] { build }, Foe(5), Foe(9), Foe(7)), Side.Player);
            CollectionAssert.AreEquivalent(new[] { 5, 9 }, hits.Take(2).Select(e => e.Target.MaxHp));
            Assert.AreEqual(2, hits[0].Amount);
        }

        [Test]
        public void TwoTorsos_AddBothTorsos()
        {
            var build = Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.GeneTwoTorsos, PartCatalog.TorsoPolice);
            Assert.AreEqual(PartCatalog.TorsoFat.Hp + PartCatalog.TorsoPolice.Hp, build.MaxHp);
            var report = Fight(new[] { build }, Foe(20, 3, StrikeTarget.BackOne));
            Assert.AreEqual(2, Hits(report, Side.Enemy)[0].Amount);
        }

        [Test]
        public void FourLegs_UseBothLegs_AndSufferFromRowStrikes()
        {
            var build = Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.GeneFourLegs, PartCatalog.LegDog, PartCatalog.LegPillar);
            Assert.AreEqual(TurnOrder.Normal, build.Order);
            Assert.AreEqual(PartCatalog.TorsoFat.Hp + PartCatalog.LegPillar.Hp, build.MaxHp);
            Assert.AreEqual(2, Hits(Fight(new[] { build }, Foe(20, 1, StrikeTarget.FrontRow)), Side.Enemy)[0].Amount);
        }

        [Test]
        public void ClosingAGene_GivesBackItsExtraPart()
        {
            var build = Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.GeneTwoTorsos, PartCatalog.TorsoPolice);
            CollectionAssert.AreEquivalent(new[] { PartCatalog.GeneTwoTorsos, PartCatalog.TorsoPolice }, build.Unsew(SewSlot.Gene1).Select(p => p.Part));
        }

        // ---------- Tiến hóa ----------

        [Test]
        public void Evolution_NeedsLevelTwoAndAWorkingPart()
        {
            var bomber = Fat(PartCatalog.HeadNormal, PartCatalog.ArmBomb.Upgraded);
            Assert.IsFalse(new AbilitySet(AbilityCatalog.ToxicGas).CanEvolve(AbilityCatalog.ToxicGas, new[] { bomber }));
            var set = new AbilitySet(AbilityCatalog.ToxicGas, AbilityCatalog.ToxicGas);
            Assert.IsFalse(set.CanEvolve(AbilityCatalog.ToxicGas, new[] { Bait() }));
            Assert.IsTrue(set.CanEvolve(AbilityCatalog.ToxicGas, new[] { bomber }));
            bomber.Wear(SewSlot.Arm, 9);
            Assert.IsFalse(set.CanEvolve(AbilityCatalog.ToxicGas, new[] { bomber }));
        }

        [Test]
        public void PlagueBomb_MakesTheRowBleed()
        {
            var report = Fight(Evolved(AbilityCatalog.ToxicGas), new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmBomb) }, Foe(20), Foe(20));
            Assert.AreEqual(2, Of(report, BattleEventType.Fatigue).Count(e => e.Round == 1 && e.Target.Side == Side.Enemy));
        }

        [Test]
        public void CorpseChain_DeadEnemiesHurtTheirRow()
        {
            var report = Fight(Evolved(AbilityCatalog.Fuse), new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw) }, Foe(2), Foe(1), Foe(2));
            Assert.AreEqual(1, report.Rounds);
            Assert.IsTrue(report.Won);
        }

        [Test]
        public void GreatHunger_RaisesABaitFromEachDeadEnemy()
        {
            var report = Fight(Evolved(AbilityCatalog.Hunger), new[] { Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw) }, Foe(2), Foe(8));
            Assert.AreEqual(Side.Enemy, Of(report, BattleEventType.Summon)[0].Actor.Side);
            Assert.AreEqual("Zombie mồi", Of(report, BattleEventType.Summon)[0].Target.Name);
        }

        [Test]
        public void UndyingGraveyard_RevivesAtFullHp()
        {
            var revive = Of(Fight(Evolved(AbilityCatalog.RiseAgain), new[] { Build(PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmClaw) }, Foe(30, 9)), BattleEventType.Revive)[0];
            Assert.AreEqual(revive.Target.MaxHp, revive.HpAfter);
        }

        // ---------- Khả năng mới ----------

        [Test]
        public void TwoFaced_CountsTheTorsoFamilyAgain()
        {
            var medic = Build(PartCatalog.HeadNormal, PartCatalog.TorsoMedic, PartCatalog.ArmClaw);
            Assert.AreEqual(1, Families.Count(new[] { medic }, Family.Medic));
            Assert.AreEqual(2, Families.Count(new[] { medic }, Family.Medic, new AbilitySet(AbilityCatalog.TwoFaced)));
            Assert.AreEqual(3, Families.Count(new[] { medic }, Family.Medic, new AbilitySet(AbilityCatalog.TwoFaced, AbilityCatalog.TwoFaced)));
        }

        [Test]
        public void NerveLink_NeighbourStrikesToo_OncePerRound()
        {
            var squad = new[] { Fat(PartCatalog.HeadCrushed, PartCatalog.ArmClaw), Fat(PartCatalog.HeadNurse, PartCatalog.ArmClaw) };
            var report = Fight(new AbilitySet(AbilityCatalog.NerveLink), squad, Foe(12), Foe(12));
            var linked = report.Fighters.Single(f => f.StartSlot == 1 && f.Side == Side.Player);
            Assert.Greater(linked.Activations, 0);
            Assert.IsTrue(Of(report, BattleEventType.Ability).GroupBy(e => e.Round).All(g => g.Count() == 1));
        }

        [Test]
        public void BloodPact_GivesMeat_AndEndsTheRunAtTwoLosses()
        {
            var run = new Run(1);
            run.Abilities.Add(AbilityCatalog.BloodPact);
            for (int i = 0; i < 6; i++) run.Squad[i] = new ZombieBuild();
            run.Squad[0] = Build(PartCatalog.HeadNurse, PartCatalog.TorsoThin, PartCatalog.ArmClaw);
            run.Go(0);
            run.Fight();
            run.Go(0);
            Assert.AreEqual(run.Body.Meat + 5, run.Meat);
            run.Fight();
            Assert.AreEqual(RunPhase.Lost, run.Phase);
        }

        // ---------- Hai thân trong đội hình ----------

        [Test]
        public void TwoTorsos_TakeBothSlotsOfTheirColumn()
        {
            var run = new Run(1);
            run.Go(0);
            run.Squad[1] = new ZombieBuild();
            run.Squad[0] = Fat(PartCatalog.HeadNormal, PartCatalog.ArmClaw, PartCatalog.GeneTwoTorsos);
            Assert.IsTrue(run.IsBlocked(3));
            Assert.AreEqual(1, run.BuyZombie());
            run.Swap(0, 4);
            Assert.IsTrue(run.Squad[4].IsWide);
            Assert.IsTrue(run.Squad[1].IsEmpty);
            Assert.IsFalse(run.Squad[3].IsEmpty, "con ở cột kia phải nhường cả cột");
        }

        [Test]
        public void BaitsDoNotCountTowardHiddenParts()
        {
            var boss = Encounter.ForBoss(EnemyCatalog.ScientistGas, 3, new System.Random(1));
            var fighters = Enumerable.Range(0, 6).Select(i => new { i }).Select(x => new Fighter { Side = Side.Player, Summoned = x.i > 1 }).ToList();
            Assert.AreEqual(HiddenPart.Heart, HiddenParts.FoundIn(boss, new BattleReport { Won = true, Rounds = 9, Fighters = fighters }));
        }
    }
}