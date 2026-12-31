using System.Linq;
using KeKhauXac.Core;
using NUnit.Framework;

namespace KeKhauXac.Tests
{
    public class SellTests
    {
        static Run Sewing()
        {
            var run = new Run(1);
            run.Go(0);
            return run;
        }

        static void Give(Run run, Piece piece)
        {
            var build = new ZombieBuild(PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmClaw);
            run.Squad[5] = build;
            var slot = build.BestSlotFor(piece.Part).Value;
            build.Sew(slot, piece);
            run.Unsew(5, slot);
            run.Squad[5] = new ZombieBuild();
            Assert.Greater(run.CountOf(piece), 0);
        }

        static void CheckSale(Run run, Piece piece)
        {
            int meat = run.Meat;
            int count = run.CountOf(piece);
            var shop = run.Shop.ToArray();
            Assert.IsTrue(run.CanSell(piece));
            Assert.IsTrue(run.Sell(piece));
            Assert.AreEqual(meat + RunRules.SellPrice, run.Meat);
            Assert.AreEqual(count - 1, run.CountOf(piece));
            CollectionAssert.AreEqual(shop, run.Shop);
        }

        static void CheckRejected(Run run, Piece piece)
        {
            int meat = run.Meat;
            var stash = run.Stash.ToDictionary(p => p, p => run.CountOf(p));
            Assert.IsFalse(run.CanSell(piece));
            Assert.IsFalse(run.Sell(piece));
            Assert.AreEqual(meat, run.Meat);
            CollectionAssert.AreEquivalent(stash, run.Stash.ToDictionary(p => p, p => run.CountOf(p)));
        }

        [Test]
        public void SellsOneCopyFromStack()
        {
            var run = Sewing();
            var piece = new Piece(PartCatalog.ArmClaw);
            Give(run, piece);
            Give(run, piece);
            CheckSale(run, piece);
        }

        [Test]
        public void SellingWornCopyKeepsFreshCopy()
        {
            var run = Sewing();
            var fresh = new Piece(PartCatalog.ArmBomb);
            var worn = new Piece(PartCatalog.ArmBomb, 1);
            Give(run, fresh);
            Give(run, worn);
            CheckSale(run, worn);
            Assert.AreEqual(1, run.CountOf(fresh));
            CheckRejected(run, worn);
        }

        [Test]
        public void SellsTorsoWithoutDurability()
        {
            var run = Sewing();
            var piece = new Piece(PartCatalog.TorsoNormal);
            Assert.AreEqual(0, piece.Durability);
            Give(run, piece);
            CheckSale(run, piece);
        }

        [Test]
        public void RejectsBrokenPart()
        {
            var run = Sewing();
            var piece = new Piece(PartCatalog.ArmBomb, 0);
            Give(run, piece);
            CheckRejected(run, piece);
        }

        [Test]
        public void RejectsGene()
        {
            var run = Sewing();
            var piece = new Piece(PartCatalog.GeneTwoHeads);
            Give(run, piece);
            CheckRejected(run, piece);
        }

        [Test]
        public void RejectsMissingPart()
        {
            var run = Sewing();
            var piece = new Piece(PartCatalog.ArmClaw);
            Assert.AreEqual(0, run.CountOf(piece));
            CheckRejected(run, piece);
        }

        [Test]
        public void RejectsSaleDuringPathSelection()
        {
            var run = new Run(1, new RunSetup { Body = BodyCatalog.Firefighter });
            var piece = new Piece(PartCatalog.ArmBomb);
            Assert.AreEqual(RunPhase.Path, run.Phase);
            Assert.Greater(run.CountOf(piece), 0);
            CheckRejected(run, piece);
        }

        [Test]
        public void BrainAndUpgradedArmSellForSamePrice()
        {
            var run = Sewing();
            foreach (var piece in new[] { new Piece(PartCatalog.BrainHunter), new Piece(PartCatalog.ArmBomb.Upgraded) })
            {
                Give(run, piece);
                CheckSale(run, piece);
            }
        }
    }
}
