using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>Bộ số ngẫu nhiên lưu được: nhớ đã bốc mấy lần, lúc mở lại thì bốc bỏ đúng bấy nhiêu lần.</summary>
    sealed class SavedRandom : Random
    {
        public readonly int Seed;
        public int Draws { get; private set; }

        public SavedRandom(int seed, int draws = 0) : base(seed)
        {
            Seed = seed;
            while (Draws < draws) Next();
        }

        public override int Next()
        {
            Draws++;
            return base.Next();
        }

        public override int Next(int maxValue)
        {
            Draws++;
            return base.Next(maxValue);
        }
    }

    // Các lớp dưới đây chỉ có trường công khai kiểu đơn giản để giao diện lưu thành JSON.

    [Serializable]
    public sealed class PieceSave
    {
        public string Part;
        public int Durability;
        /// <summary>Số bản, chỉ dùng cho kho.</summary>
        public int Count;
        /// <summary>Tên ô, chỉ dùng cho zombie.</summary>
        public string Slot;
    }

    [Serializable]
    public sealed class ZombieSave
    {
        public List<PieceSave> Pieces = new List<PieceSave>();
    }

    [Serializable]
    public sealed class AbilitySave
    {
        public string Name;
        public int Level;
        public bool Evolved;
    }

    [Serializable]
    public sealed class EncounterSave
    {
        public string Name = "";
        public List<string> Slots = new List<string>();
        public int BonusHp;
        public int BonusDamage;
        public bool IsHard;
        public int BossStage;
        public bool IsFinal;
        public string Event = "";
    }

    /// <summary>Một run đang chơi dở. Đổi tên trường, tên bộ phận hay luật làm run cũ sai đi thì tăng CurrentVersion.</summary>
    [Serializable]
    public sealed class RunSave
    {
        public const int CurrentVersion = 1;

        /// <summary>0 là không có run nào.</summary>
        public int Version;
        public int Seed;
        public int Draws;
        public string Body;
        public List<string> Powers = new List<string>();
        public bool FinalUnlocked;
        public List<string> Bosses = new List<string>();
        public string Phase;
        public int FightNumber;
        public int Losses;
        public int Meat;
        public int BonusMeat;
        public int FreeRepairs;
        public bool LostLastFight;
        public bool Evaded;
        public int HeartSlot;
        /// <summary>Không có ô nào nghĩa là chưa chọn trận.</summary>
        public EncounterSave Encounter = new EncounterSave();
        public List<EncounterSave> Paths = new List<EncounterSave>();
        public List<string> Seen = new List<string>();
        public List<string> SeenEvents = new List<string>();
        /// <summary>Những việc đã làm ở sự kiện trước mà sự kiện sau còn nhớ.</summary>
        public List<string> Memories = new List<string>();
        public List<string> Locked = new List<string>();
        public int Dna;
        public bool Replaying;
        public string EventResult = "";
        public List<string> Shop = new List<string>();
        public List<string> LootParts = new List<string>();
        public List<string> LootGenes = new List<string>();
        public int PartPicks;
        public int GenePicks;
        public List<AbilitySave> Abilities = new List<AbilitySave>();
        public List<string> AbilityOptions = new List<string>();
        public int AbilityRerolls;
        public List<PieceSave> Stash = new List<PieceSave>();
        public List<ZombieSave> Squad = new List<ZombieSave>();
    }

    /// <summary>Lưu và mở lại một run. Mở lại rồi chơi tiếp thì mọi thứ diễn ra y như không hề dừng.</summary>
    public sealed partial class Run
    {
        public RunSave Save() => new RunSave
        {
            Version = RunSave.CurrentVersion, Seed = random.Seed, Draws = random.Draws,
            Body = Body.Id, Powers = setup.Powers.Select(p => p.ToString()).ToList(), FinalUnlocked = setup.FinalUnlocked,
            Bosses = bosses.Select(b => b.Key).ToList(), Phase = Phase.ToString(), FightNumber = FightNumber,
            Losses = Losses, Meat = Meat, BonusMeat = bonusMeat, FreeRepairs = FreeRepairs, LostLastFight = lostLastFight, Evaded = evaded,
            HeartSlot = HeartSlot, Encounter = Encounter?.Save() ?? new EncounterSave(), Paths = paths.Select(p => p.Save()).ToList(),
            Seen = seenEncounters.ToList(), SeenEvents = seenEvents.ToList(), EventResult = EventResult,
            Memories = memories.ToList(), Locked = setup.Locked.ToList(), Dna = Dna, Replaying = replaying, Shop = shop.Select(p => p?.Id ?? "").ToList(),
            LootParts = lootParts.Select(p => p.Id).ToList(), LootGenes = lootGenes.Select(p => p.Id).ToList(), PartPicks = PartPicksLeft, GenePicks = GenePicksLeft,
            Abilities = Abilities.Owned.Select(a => new AbilitySave { Name = a.Name, Level = Abilities.LevelOf(a), Evolved = Abilities.IsEvolved(a) }).ToList(),
            AbilityOptions = abilityOptions.Select(a => a.Name).ToList(), AbilityRerolls = AbilityRerollsLeft,
            Stash = Stash.Select(p => new PieceSave { Part = p.Part.Id, Durability = p.Durability, Count = CountOf(p) }).ToList(),
            Squad = Squad.Select(SaveZombie).ToList()
        };

        static ZombieSave SaveZombie(ZombieBuild zombie) => new ZombieSave
        {
            Pieces = ZombieBuild.AllSlots.Where(s => zombie[s] != null)
                .Select(s => new PieceSave { Slot = s.ToString(), Part = zombie[s].Id, Durability = zombie.DurabilityOf(s) }).ToList()
        };

        /// <summary>Null nếu không có run nào, hoặc run được lưu từ bản game không còn hợp.</summary>
        public static Run Load(RunSave save)
        {
            if (save == null || save.Version != RunSave.CurrentVersion) return null;
            try
            {
                return new Run(save);
            }
            catch (Exception e) when (e is FormatException || e is ArgumentException || e is InvalidOperationException)
            {
                return null;
            }
        }

        static T Need<T>(T found, string what) where T : class => found ?? throw new FormatException("Không có " + what);
        static PartDef PartOf(string id) => Need(PartCatalog.Find(id), id);
        static T ParseEnum<T>(string text) where T : struct => (T)Enum.Parse(typeof(T), text ?? "");

        Run(RunSave save)
        {
            random = new SavedRandom(save.Seed, save.Draws);
            setup = new RunSetup
            {
                Body = Need(BodyCatalog.Find(save.Body), save.Body),
                Powers = save.Powers.Select(ParseEnum<HiddenPart>).ToList(),
                FinalUnlocked = save.FinalUnlocked,
                Locked = save.Locked.Where(id => !PartCatalog.IsRemoved(id)).ToList()
            };
            bosses = save.Bosses.Select(k => Need(EnemyCatalog.Find(k), k)).ToArray();
            shop = save.Shop.Select(id => id == "" || PartCatalog.IsRemoved(id) ? null : PartOf(id)).ToArray();
            if (bosses.Length != RunRules.StageCount || shop.Length != Body.ShopSize || save.Squad.Count != Squad.Length) throw new FormatException("Run lưu thiếu dữ liệu");

            Phase = ParseEnum<RunPhase>(save.Phase);
            FightNumber = save.FightNumber;
            Losses = save.Losses;
            Meat = save.Meat;
            bonusMeat = save.BonusMeat;
            FreeRepairs = save.FreeRepairs;
            lostLastFight = save.LostLastFight;
            evaded = save.Evaded;
            Encounter = save.Encounter.Slots.Count == 0 ? null : Encounter.Load(save.Encounter);
            if (Encounter == null && Phase != RunPhase.Path) throw new FormatException("Run lưu thiếu trận đấu");
            paths.AddRange(save.Paths.Select(Encounter.Load));
            seenEncounters.UnionWith(save.Seen);
            seenEvents.AddRange(save.SeenEvents);
            memories.AddRange(save.Memories);
            Dna = save.Dna;
            replaying = save.Replaying;
            EventResult = save.EventResult ?? "";
            if (Phase == RunPhase.Event && Encounter.Event == null) throw new FormatException("Run lưu thiếu sự kiện");
            lootParts.AddRange(save.LootParts.Select(PartOf));
            lootGenes.AddRange(save.LootGenes.Where(id => !PartCatalog.IsRemoved(id)).Select(PartOf));
            PartPicksLeft = save.PartPicks;
            GenePicksLeft = Math.Min(save.GenePicks, lootGenes.Count);

            Abilities.HpPenalty = Body.HpPenalty;
            foreach (var saved in save.Abilities)
            {
                var ability = Need(AbilityCatalog.Find(saved.Name), saved.Name);
                for (int i = 0; i < saved.Level; i++) Abilities.Add(ability);
                if (saved.Evolved) Abilities.Evolve(ability);
            }
            abilityOptions.AddRange(save.AbilityOptions.Select(n => Need(AbilityCatalog.Find(n), n)));
            AbilityRerollsLeft = save.AbilityRerolls;

            foreach (var piece in save.Stash.Where(p => !PartCatalog.IsRemoved(p.Part))) stash[new Piece(PartOf(piece.Part), piece.Durability)] = piece.Count;
            for (int i = 0; i < Squad.Length; i++)
            {
                Squad[i] = EmptyZombie();
                foreach (var saved in save.Squad[i].Pieces)
                {
                    if (PartCatalog.IsRemoved(saved.Part)) continue;
                    var piece = new Piece(PartOf(saved.Part), saved.Durability);
                    // Ô Chân thứ hai mất theo gen Bốn chân, nên cái chân ở đó về kho.
                    if (saved.Slot == "Leg2") AddToStash(piece);
                    else Squad[i].Restore(ParseEnum<SewSlot>(saved.Slot), piece);
                }
            }
            if (save.HeartSlot >= 0 && save.HeartSlot < Squad.Length) heartZombie = Squad[save.HeartSlot];
        }
    }
}