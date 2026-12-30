using System.Linq;
using System.Reflection;
using KeKhauXac.Core;
using NUnit.Framework;
using UnityEngine;

namespace KeKhauXac.Tests
{
    public class CodexTests
    {
        [Test]
        public void NewProfileHasAnEmptyBook()
        {
            var profile = new Profile();
            Assert.IsFalse(PartCatalog.All.Any(profile.HasSeen));
        }

        [Test]
        public void DiscoverRecordsEachPartOnce()
        {
            var profile = new Profile();
            Assert.IsTrue(profile.Discover(new[] { PartCatalog.ArmBomb, null, PartCatalog.ArmBomb }));
            Assert.IsFalse(profile.Discover(new[] { PartCatalog.ArmBomb }));
            Assert.AreEqual(1, profile.SeenParts.Count);
            Assert.IsTrue(profile.HasSeen(PartCatalog.ArmBomb));
            Assert.IsFalse(profile.HasSeen(PartCatalog.ArmGun));
        }

        [Test]
        public void UpgradedPartOpensItsBasePart()
        {
            var profile = new Profile();
            profile.Discover(new[] { PartCatalog.ArmBomb.Upgraded });
            Assert.IsTrue(profile.HasSeen(PartCatalog.ArmBomb));
            Assert.IsFalse(profile.Discover(new[] { PartCatalog.ArmBomb }));
        }

        [Test]
        public void BookSurvivesSavingAndOldSavesStillLoad()
        {
            var profile = new Profile { Wins = 2 };
            profile.Discover(new[] { PartCatalog.LegDog });
            Assert.IsTrue(JsonUtility.FromJson<Profile>(JsonUtility.ToJson(profile)).HasSeen(PartCatalog.LegDog));

            var old = JsonUtility.FromJson<Profile>("{\"RunsFinished\":3,\"Wins\":1,\"Parts\":[\"Heart\"]}");
            Assert.AreEqual(1, old.Wins);
            Assert.IsTrue(old.Has(HiddenPart.Heart));
            Assert.IsFalse(old.HasSeen(PartCatalog.LegDog));
            Assert.IsTrue(old.Discover(new[] { PartCatalog.LegDog }));
        }

        [Test]
        public void EveryPartIsOnAPageAndSaysWhereToFindIt()
        {
            CollectionAssert.AreEquivalent(PartCatalog.All, Codex.Kinds.SelectMany(Codex.PartsOf));
            foreach (var part in PartCatalog.All) Assert.IsNotEmpty(Codex.SourceOf(part), part.Name);
            StringAssert.Contains("Lính cưa", Codex.SourceOf(PartCatalog.ArmSaw));
            StringAssert.DoesNotContain("cửa hàng", Codex.SourceOf(PartCatalog.ArmSaw));
        }

        [Test]
        public void EveryEnemyThatDropsPartsIsListed()
        {
            var enemies = typeof(EnemyCatalog).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Select(f => f.GetValue(null)).OfType<EnemyDef>().Where(e => e.Drops.Length > 0);
            CollectionAssert.AreEquivalent(enemies, Codex.Droppers);
        }
    }
}