using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>Dụng cụ Nhà khoa học dùng mỗi 3 vòng.</summary>
    public enum ScientistTool { None, Vaccine, Gas, Scalpel }

    public sealed class EnemyDef
    {
        public readonly string Name;
        public readonly int Hp;
        /// <summary>Có nhiều đòn thì đổi giữa chúng, xem ShiftEveryHp và ShiftEveryRound.</summary>
        public readonly Strike[] Strikes;
        /// <summary>Bộ phận có thể rơi. Chỉ gồm những bộ phận đã có trong code.</summary>
        public readonly PartDef[] Drops;

        /// <summary>Luật riêng, viết thành câu cho người chơi đọc trước trận.</summary>
        public string Note = "";
        /// <summary>Vai của trùm trong truyện.</summary>
        public string Story = "";

        /// <summary>Cứ bấy nhiêu vòng thì gọi thêm một con vào ô trống. 0 là không gọi.</summary>
        public int SummonEvery;
        /// <summary>Chỉ gọi một lần, ở vòng SummonEvery.</summary>
        public bool SummonOnce;
        public EnemyDef[] Summons;

        /// <summary>Hồi bấy nhiêu máu mỗi khi một zombie của người chơi chết.</summary>
        public int HealOnZombieDeath;
        public int TurnsPerRound = 1;
        public int BleedPerRound;
        public int Armor;
        /// <summary>Sát thương ít nhất mỗi đòn trúng nó, sau khi trừ giáp.</summary>
        public int MinDamage = 1;
        /// <summary>Cứ mất bấy nhiêu máu thì đổi sang đòn kế tiếp.</summary>
        public int ShiftEveryHp;
        public bool ShiftEveryRound;
        /// <summary>Địch đột biến: loại bộ phận mất 2 độ bền khi bị đánh trúng. Gen thì tắt tới hết trận.</summary>
        public PartKind? Breaks;
        public ScientistTool Tool;

        /// <summary>Trùm và đệ không được cộng máu theo chặng.</summary>
        public bool IsBoss;
        /// <summary>Đệ ở trận cuối, có thể bị rút máu và được khâu lại một lần.</summary>
        public bool IsMinion;
        /// <summary>Nhà khoa học ở trận cuối: khâu lại đệ và rút máu đệ.</summary>
        public bool IsStitcher;

        public EnemyDef(string name, int hp, Strike strike, params PartDef[] drops) : this(name, hp, new[] { strike }, drops) { }

        public EnemyDef(string name, int hp, Strike[] strikes, params PartDef[] drops)
        {
            Name = name;
            Hp = hp;
            Strikes = strikes;
            Drops = drops;
        }

        public bool IsMutant => Breaks != null;

        /// <summary>Mã để lưu run. Bốn bản Nhà khoa học trùng tên nên phải thêm dụng cụ.</summary>
        public string Key => IsStitcher ? Name + ":final" : Tool == ScientistTool.None ? Name : $"{Name}:{Tool}";

        /// <summary>Máu tối đa khi địch thường được cộng thêm theo chặng.</summary>
        public int MaxHpWith(int bonusHp) => IsBoss && !IsStitcher ? Hp : Hp + bonusHp;

        /// <summary>Câu ngắn trên lá bài.</summary>
        public string CardText => TextUtil.Capitalize(Strikes[0].Describe()) + (IsMutant ? $", {BreakText}" : "");

        /// <summary>Địch đột biến làm hại phần nào, viết ngắn cho người chơi đọc trước trận.</summary>
        public string BreakText => Breaks == PartKind.Gene ? "tắt 1 Gen" : $"phá {TextUtil.NameOf(Breaks.Value)}";
    }

    /// <summary>Toàn bộ địch và trùm, chỉ số theo mục 5 và 9 của GDD. Muốn cân bằng lại thì sửa số ở đây.</summary>
    public static class EnemyCatalog
    {
        static Strike Front(int amount) => new Strike(StrikeTarget.FrontOne, amount);
        static Strike Row(int amount) => new Strike(StrikeTarget.FrontRow, amount);
        static Strike Back(int amount) => new Strike(StrikeTarget.BackOne, amount);

        // Địch thường
        public static readonly EnemyDef Civilian = new EnemyDef("Dân thường", 3, Front(1),
            PartCatalog.HeadNormal, PartCatalog.TorsoThin, PartCatalog.ArmClaw);
        public static readonly EnemyDef Police = new EnemyDef("Cảnh sát", 4, Front(2),
            PartCatalog.TorsoPolice, PartCatalog.ArmBomb);
        public static readonly EnemyDef Hunter = new EnemyDef("Thợ săn", 4, Back(3),
            PartCatalog.HeadDog, PartCatalog.HeadWolf, PartCatalog.ArmGun);
        public static readonly EnemyDef Nurse = new EnemyDef("Y tá", 3, new Strike(StrikeTarget.WeakestAlly, 2),
            PartCatalog.HeadNurse, PartCatalog.ArmSyringe);
        public static readonly EnemyDef Flamer = new EnemyDef("Lính phun lửa", 5, Row(1),
            PartCatalog.TorsoFat, PartCatalog.HeadCrushed);
        public static readonly EnemyDef Soldier = new EnemyDef("Lính", 6, Front(3),
            PartCatalog.HeadSoldier, PartCatalog.TorsoSoldier);

        // Địch đột biến
        public static readonly EnemyDef Sawyer = new EnemyDef("Lính cưa", 6, Front(2), PartCatalog.ArmSaw) { Breaks = PartKind.Arm };
        public static readonly EnemyDef SkullChewer = new EnemyDef("Kẻ nhai sọ", 8, Front(2)) { Breaks = PartKind.Head };
        public static readonly EnemyDef GnawDog = new EnemyDef("Chó gặm", 4, Back(1)) { Breaks = PartKind.Leg };
        public static readonly EnemyDef BrainSucker = new EnemyDef("Kẻ hút não", 6, Back(1)) { Breaks = PartKind.Brain };
        public static readonly EnemyDef Injector = new EnemyDef("Lính tiêm", 5, new Strike(StrikeTarget.MostGenes, 1)) { Breaks = PartKind.Gene };
        public static readonly EnemyDef[] Mutants = { Sawyer, SkullChewer, GnawDog, BrainSucker, Injector };

        // Trùm chặng 1
        public static readonly EnemyDef PoliceChief = new EnemyDef("Cảnh sát trưởng", 20, Front(2))
        {
            IsBoss = true, SummonEvery = 2, Summons = new[] { Police },
            Note = "Mỗi 2 vòng gọi thêm một cảnh sát",
            Story = "Kẻ đã bắt bạn giao cho phòng thí nghiệm"
        };
        public static readonly EnemyDef MorgueDirector = new EnemyDef("Giám đốc nhà xác", 20, Front(2))
        {
            IsBoss = true, HealOnZombieDeath = 3,
            Note = "Hồi 3 máu mỗi khi một zombie của bạn chết",
            Story = "Kẻ ký giấy thu xác và làm ngơ những cái xác thiếu"
        };
        public static readonly EnemyDef PackLeader = new EnemyDef("Con đầu đàn", 20, Front(2))
        {
            IsBoss = true, TurnsPerRound = 2, BleedPerRound = 1,
            Note = "Hành động 2 lần mỗi vòng, tự mất 1 máu cuối vòng",
            Story = "Mẫu hỏng đầu tiên bị tuồn ra ngoài giết người"
        };

        // Trùm chặng 2
        public static readonly EnemyDef ArmoredTruck = new EnemyDef("Xe bọc thép", 30, Row(2))
        {
            IsBoss = true, Armor = 2, MinDamage = 0,
            Note = "Giảm 2 sát thương mỗi đòn, đòn yếu không xuyên được giáp",
            Story = "Kẻ chở bạn ra bãi xác và bịt đầu mối"
        };
        public static readonly EnemyDef Releaser = new EnemyDef("Kẻ thả mẫu", 30, Back(2))
        {
            IsBoss = true, SummonEvery = 3, Summons = Mutants,
            Note = "Mỗi 3 vòng thả một địch đột biến ngẫu nhiên",
            Story = "Kẻ đem các mẫu hỏng thả vào thành phố"
        };
        public static readonly EnemyDef FailedSuperhuman = new EnemyDef("Siêu nhân lỗi", 30,
            new[] { Front(3), Back(3), new Strike(StrikeTarget.Healthiest, 3) })
        {
            IsBoss = true, ShiftEveryHp = 10,
            Note = "Cứ mất 10 máu thì đổi mục tiêu: hàng trước, hàng sau, rồi con nhiều máu nhất",
            Story = "Bản ghép gần thành công nhất, đã phát điên"
        };

        // Trùm chặng 3
        const string ScientistStory = "Kẻ cầm dao, và ghi hai chữ “thất bại”";
        public static readonly EnemyDef ScientistVaccine = new EnemyDef("Nhà khoa học", 40, Back(3))
        {
            IsBoss = true, Tool = ScientistTool.Vaccine,
            Note = "Mang Vaccine: mỗi 3 vòng vô hiệu đầu của một zombie", Story = ScientistStory
        };
        public static readonly EnemyDef ScientistGas = new EnemyDef("Nhà khoa học", 40, Back(3))
        {
            IsBoss = true, Tool = ScientistTool.Gas,
            Note = "Mang Bình khí: mỗi 3 vòng gây 1 sát thương lên cả bầy", Story = ScientistStory
        };
        public static readonly EnemyDef ScientistScalpel = new EnemyDef("Nhà khoa học", 40, Back(3))
        {
            IsBoss = true, Tool = ScientistTool.Scalpel,
            Note = "Mang Dao mổ: mỗi 3 vòng trừ 1 độ bền mọi bộ phận của zombie nhiều máu nhất", Story = ScientistStory
        };

        public static readonly EnemyDef[] FirstBosses = { PoliceChief, MorgueDirector, PackLeader };
        public static readonly EnemyDef[] SecondBosses = { ArmoredTruck, Releaser, FailedSuperhuman };
        public static readonly EnemyDef[] Scientists = { ScientistVaccine, ScientistGas, ScientistScalpel };

        // Trận cuối
        public static readonly EnemyDef FinalScientist = new EnemyDef("Nhà khoa học", 25, Back(3))
        {
            IsBoss = true, IsStitcher = true,
            Note = "Cuối vòng 3, 6 và 9 khâu lại một đệ. Hết máu mà còn đệ đứng thì một đệ gục thay",
            Story = "Ông ta đã tự tiêm huyết thanh, và khâu hai trùm bạn vừa hạ thành đệ"
        };

        static readonly Dictionary<EnemyDef, EnemyDef> minions = new Dictionary<EnemyDef, EnemyDef>
        {
            [PoliceChief] = new EnemyDef("Đệ Cảnh sát trưởng", 10, Front(2)) { IsMinion = true, SummonEvery = 3, SummonOnce = true, Summons = new[] { Police }, Note = "Vòng 3 gọi một cảnh sát" },
            [MorgueDirector] = new EnemyDef("Đệ Giám đốc", 10, Front(2)) { IsMinion = true, HealOnZombieDeath = 2, Note = "Hồi 2 máu mỗi khi zombie của bạn chết" },
            [PackLeader] = new EnemyDef("Đệ Con đầu đàn", 10, Front(1)) { IsMinion = true, TurnsPerRound = 2, Note = "Hành động 2 lần mỗi vòng" },
            [ArmoredTruck] = new EnemyDef("Đệ Xe bọc thép", 15, Row(1)) { IsMinion = true, Armor = 1, Note = "Giảm 1 sát thương mỗi đòn" },
            [Releaser] = new EnemyDef("Đệ Kẻ thả mẫu", 15, Back(1)) { IsMinion = true, SummonEvery = 3, SummonOnce = true, Summons = new[] { GnawDog }, Note = "Vòng 3 thả một Chó gặm" },
            [FailedSuperhuman] = new EnemyDef("Đệ Siêu nhân lỗi", 15, new[] { Front(2), Back(2) }) { IsMinion = true, ShiftEveryRound = true, Note = "Mỗi vòng đổi giữa hàng trước và hàng sau" }
        };

        public static EnemyDef MinionOf(EnemyDef boss) => minions[boss];

        static readonly Dictionary<string, EnemyDef> byKey = new[] { Civilian, Police, Hunter, Nurse, Flamer, Soldier, FinalScientist }
            .Concat(Mutants).Concat(FirstBosses).Concat(SecondBosses).Concat(Scientists).Concat(minions.Values).ToDictionary(e => e.Key);

        /// <summary>Null nếu không có, ví dụ file lưu từ bản game khác.</summary>
        public static EnemyDef Find(string key) => key != null && byKey.TryGetValue(key, out var enemy) ? enemy : null;
    }

    /// <summary>Một đội hình địch: ô 0-2 là hàng trước, ô 3-5 là hàng sau, từ trên xuống.</summary>
    public sealed class Encounter
    {
        public readonly string Name;
        public readonly EnemyDef[] Slots;
        /// <summary>Trận khó: nhặt được nhiều hơn và có lọ gen.</summary>
        public readonly bool IsHard;
        /// <summary>Trùm của chặng 1, 2 hay 3. 0 là trận thường.</summary>
        public readonly int BossStage;
        public readonly bool IsFinal;
        /// <summary>Máu cộng thêm cho địch thường ở các chặng sau.</summary>
        public readonly int BonusHp;

        Encounter(string name, EnemyDef[] slots, int bonusHp, bool isHard = false, int bossStage = 0, bool isFinal = false)
        {
            Name = name;
            Slots = slots;
            BonusHp = bonusHp;
            IsHard = isHard;
            BossStage = bossStage;
            IsFinal = isFinal;
        }

        /// <summary>Sự kiện diễn ra trước trận này, null nếu không có.</summary>
        public EventDef Event { get; private set; }

        Encounter Copy(int bonusHp, EventDef gameEvent) => new Encounter(Name, Slots, bonusHp, IsHard, BossStage, IsFinal) { Event = gameEvent };
        public Encounter WithEvent(EventDef gameEvent) => Copy(BonusHp, gameEvent);
        public Encounter WithBonusHp(int extra) => Copy(BonusHp + extra, Event);

        public EncounterSave Save() => new EncounterSave
        {
            Name = Name, Slots = Slots.Select(e => e?.Key ?? "").ToList(), BonusHp = BonusHp, IsHard = IsHard, BossStage = BossStage, IsFinal = IsFinal, Event = Event?.Id ?? ""
        };

        public static Encounter Load(EncounterSave save) =>
            new Encounter(save.Name, save.Slots.Select(k => k == "" ? null : EnemyCatalog.Find(k) ?? throw new FormatException("Không có địch " + k)).ToArray(),
                save.BonusHp, save.IsHard, save.BossStage, save.IsFinal)
            {
                Event = string.IsNullOrEmpty(save.Event) ? null : EventCatalog.Find(save.Event) ?? throw new FormatException("Không có sự kiện " + save.Event)
            };

        public bool IsBoss => BossStage > 0 || IsFinal;
        public bool GivesGene => IsHard || BossStage > 0;
        public bool HasMutant => Slots.Any(e => e != null && e.IsMutant);
        public EnemyDef Boss => Slots.FirstOrDefault(e => e != null && e.IsBoss);
        public List<PartDef> Drops => Slots.Where(e => e != null).SelectMany(e => e.Drops).Distinct().ToList();

        public int MaxHpOf(EnemyDef enemy) => enemy.MaxHpWith(BonusHp);

        // ---------- Đội hình ----------

        sealed class Template
        {
            public readonly string Name;
            public readonly bool IsHard;
            public readonly EnemyDef[] Slots;

            public Template(string name, bool isHard, params EnemyDef[] slots)
            {
                Name = name;
                IsHard = isHard;
                Slots = slots;
            }
        }

        static readonly EnemyDef Civ = EnemyCatalog.Civilian, Pol = EnemyCatalog.Police, Hun = EnemyCatalog.Hunter,
            Nur = EnemyCatalog.Nurse, Fla = EnemyCatalog.Flamer, Sol = EnemyCatalog.Soldier;

        /// <summary>Chỗ của một địch đột biến, bốc ngẫu nhiên khi dựng trận.</summary>
        static readonly EnemyDef Mut = new EnemyDef("Đột biến", 1, new Strike(StrikeTarget.FrontOne, 1));

        static readonly Template[] Fight1 =
        {
            new Template("Đám dân thường", false, Civ, Civ, Civ, null, null, null),
            new Template("Nhóm tuần đêm", false, Pol, Civ, null, null, null, null),
            new Template("Đường vắng", false, Civ, null, Civ, null, Hun, null)
        };

        static readonly Template[] Fight2 =
        {
            new Template("Ba cảnh sát", false, Pol, Pol, Pol, null, null, null),
            new Template("Chuyến săn", false, Civ, Civ, Civ, Hun, null, Hun),
            new Template("Xe cứu thương", false, Pol, Civ, Pol, null, Nur, null)
        };

        static readonly Template[] Fight3 =
        {
            new Template("Ngã tư", false, Pol, Civ, Pol, Hun, null, Nur),
            new Template("Đội tuần tra", false, Pol, Fla, Pol, null, Hun, null),
            new Template("Chốt chặn", true, Pol, Pol, Pol, Hun, Nur, Hun),
            new Template("Tổ phun lửa", true, Fla, Pol, Fla, Nur, Hun, null)
        };

        static readonly Template[] Stage2 =
        {
            new Template("Trạm xá", false, Sol, Fla, Sol, Nur, Hun, Mut),
            new Template("Bầy thợ săn", false, Sol, Pol, Sol, Hun, Mut, Hun),
            new Template("Trạm gác", false, Sol, Pol, Sol, Mut, Nur, null),
            new Template("Lò thiêu", false, Fla, Mut, Fla, Hun, Nur, Hun),
            new Template("Đội quân y", true, Sol, Sol, Sol, Hun, Nur, Mut),
            new Template("Hàng rào lính", true, Sol, Mut, Sol, Sol, Hun, Nur),
            new Template("Tiểu đội săn", true, Sol, Mut, Sol, Hun, Hun, Hun)
        };

        static readonly Template[] Stage3 =
        {
            new Template("Đại đội", false, Sol, Sol, Sol, Mut, Hun, Mut),
            new Template("Vòng vây", false, Sol, Mut, Sol, Hun, Mut, Hun),
            new Template("Phòng mổ", false, Sol, Fla, Sol, Mut, Nur, Mut),
            new Template("Kho vũ khí", false, Sol, Mut, Sol, Sol, Nur, Mut),
            new Template("Cổng phòng thí nghiệm", true, Sol, Sol, Sol, Sol, Mut, Mut),
            new Template("Đội cận vệ", true, Mut, Sol, Sol, Hun, Sol, Mut),
            new Template("Khu thí nghiệm", true, Sol, Mut, Sol, Mut, Sol, Hun)
        };

        static readonly Dictionary<EnemyDef, EnemyDef[]> bossLineups = new Dictionary<EnemyDef, EnemyDef[]>
        {
            [EnemyCatalog.PoliceChief] = new[] { Pol, EnemyCatalog.PoliceChief, Pol, null, Hun, null },
            [EnemyCatalog.MorgueDirector] = new[] { Pol, EnemyCatalog.MorgueDirector, Pol, Hun, Nur, null },
            [EnemyCatalog.PackLeader] = new[] { Civ, EnemyCatalog.PackLeader, Civ, Hun, null, Hun },
            [EnemyCatalog.ArmoredTruck] = new[] { Sol, EnemyCatalog.ArmoredTruck, null, Hun, Mut, null },
            [EnemyCatalog.Releaser] = new[] { Sol, EnemyCatalog.Releaser, Sol, Mut, null, null },
            [EnemyCatalog.FailedSuperhuman] = new[] { Sol, EnemyCatalog.FailedSuperhuman, Sol, Nur, Mut, Hun },
            [EnemyCatalog.ScientistVaccine] = new[] { Sol, Sol, Sol, Mut, EnemyCatalog.ScientistVaccine, Mut },
            [EnemyCatalog.ScientistGas] = new[] { Sol, Sol, Sol, Mut, EnemyCatalog.ScientistGas, Mut },
            [EnemyCatalog.ScientistScalpel] = new[] { Sol, Sol, Sol, Mut, EnemyCatalog.ScientistScalpel, Mut }
        };

        static Template[] PoolFor(int fightNumber)
        {
            if (fightNumber == 1) return Fight1;
            if (fightNumber == 2) return Fight2;
            if (fightNumber == 3) return Fight3;
            return RunRules.StageOf(fightNumber) == 2 ? Stage2 : Stage3;
        }

        static EnemyDef[] Fill(EnemyDef[] slots, Random random) =>
            slots.Select(e => e == Mut ? EnemyCatalog.Mutants[random.Next(EnemyCatalog.Mutants.Length)] : e).ToArray();

        static Encounter Build(Template template, int fightNumber, Random random) =>
            new Encounter(template.Name, Fill(template.Slots, random), RunRules.BonusHpAt(fightNumber), template.IsHard);

        /// <summary>Các điểm đến trước một trận thường. Có trận khó thì luôn cho đúng một trận khó để chọn.</summary>
        public static List<Encounter> Paths(int fightNumber, int count, ICollection<string> used, Random random)
        {
            // Đội hình đã gặp trong run thì xếp sau, thiếu mới lấy lại.
            var pool = PoolFor(fightNumber).OrderBy(t => used.Contains(t.Name) ? 1 : 0).ThenBy(_ => random.Next()).ToList();
            var hard = pool.FirstOrDefault(t => t.IsHard);
            var picked = pool.Where(t => !t.IsHard).Take(hard == null ? count : count - 1).ToList();
            if (hard != null) picked.Add(hard);
            return picked.Select(t => Build(t, fightNumber, random)).ToList();
        }

        /// <summary>Đội hình khác cùng độ khó, dùng cho năng lực Lách đi.</summary>
        public static Encounter Replacement(Encounter current, int fightNumber, Random random)
        {
            var pool = PoolFor(fightNumber).Where(t => t.IsHard == current.IsHard && t.Name != current.Name).ToList();
            return Build(pool[random.Next(pool.Count)], fightNumber, random);
        }

        public static Encounter ForBoss(EnemyDef boss, int stage, Random random) =>
            new Encounter(boss.Name, Fill(bossLineups[boss], random), RunRules.BonusHpAt(stage * RunRules.FightsPerStage), bossStage: stage);

        /// <summary>Trận 13: Nhà khoa học cùng hai đệ khâu từ hai trùm đã hạ trong run.</summary>
        public static Encounter ForFinal(EnemyDef firstBoss, EnemyDef secondBoss) =>
            new Encounter("Hai người khâu xác",
                new[] { EnemyCatalog.MinionOf(firstBoss), null, EnemyCatalog.MinionOf(secondBoss), null, EnemyCatalog.FinalScientist, null },
                RunRules.FinalBonusHp, isFinal: true);
    }
}
