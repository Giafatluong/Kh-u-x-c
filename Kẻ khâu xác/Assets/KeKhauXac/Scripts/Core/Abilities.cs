using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    public enum AbilityTier { Common, Rare, Epic }

    public enum AbilityEffect { ToxicGas, ThickSkin, DirtyClaws, SpareThread, Hunger, Funeral, Fuse, RiseAgain, TwoFaced, NerveLink, BloodPact }

    /// <summary>Một thẻ khả năng: đổi luật cho cả bầy đến hết run. Chọn lại lần nữa thì lên cấp 2.</summary>
    public sealed class AbilityDef
    {
        public const int MaxLevel = 2;

        public readonly string Name;
        public readonly AbilityTier Tier;
        public readonly AbilityEffect Effect;
        /// <summary>Cấp 2 mà có bộ phận này trên sân thì tiến hóa. Null nếu thẻ không tiến hóa.</summary>
        public PartDef EvolvesWith;
        public string EvolvedName;
        /// <summary>Câu mô tả khi đã tiến hóa, thay cho câu của cấp 2.</summary>
        public string EvolvedText;
        readonly int[] amounts;
        readonly string[] descriptions;

        public AbilityDef(string name, AbilityTier tier, AbilityEffect effect, int amount1, int amount2, string description1, string description2)
        {
            Name = name;
            Tier = tier;
            Effect = effect;
            amounts = new[] { amount1, amount2 };
            descriptions = new[] { description1, description2 };
        }

        public int AmountAt(int level) => amounts[level - 1];
        public string DescriptionAt(int level) => descriptions[level - 1];

        /// <summary>Zombie này có được lợi trực tiếp từ thẻ không.</summary>
        public bool Helps(ZombieBuild build)
        {
            if (!build.IsComplete) return false;
            switch (Effect)
            {
                case AbilityEffect.ToxicGas: return build.Arms.Any(a => a.Strike.Target == StrikeTarget.FrontRow);
                case AbilityEffect.DirtyClaws: return build.Arms.Any(a => a.Strike.IsClaw);
                case AbilityEffect.Hunger: return build[SewSlot.Torso].Base == PartCatalog.TorsoThin && build.Heads.Any(h => h.Trigger == Trigger.OnTurn);
                case AbilityEffect.TwoFaced: return build.Combos.Count > 0;
                case AbilityEffect.NerveLink: return build.Heads.Any(h => h.Trigger != Trigger.OnTurn);
                default: return true;
            }
        }
    }

    /// <summary>Các khả năng đã có trong code, chỉ số lấy theo mục 5 của GDD. Muốn cân bằng lại thì sửa số ở đây.</summary>
    public static class AbilityCatalog
    {
        public static readonly AbilityDef ToxicGas = new AbilityDef("Khí độc", AbilityTier.Common, AbilityEffect.ToxicGas, 1, 2,
            "Đòn trúng cả hàng gây thêm 1 sát thương", "Đòn trúng cả hàng gây thêm 2 sát thương")
        {
            EvolvesWith = PartCatalog.ArmBomb, EvolvedName = "Bom dịch hạch", EvolvedText = "Đòn trúng cả hàng gây thêm 2 sát thương và làm địch mất 1 máu mỗi vòng"
        };
        public static readonly AbilityDef ThickSkin = new AbilityDef("Da dày", AbilityTier.Common, AbilityEffect.ThickSkin, 1, 2,
            "Mọi zombie có thêm 1 máu", "Mọi zombie có thêm 2 máu");
        public static readonly AbilityDef DirtyClaws = new AbilityDef("Móng bẩn", AbilityTier.Common, AbilityEffect.DirtyClaws, 1, 2,
            "Mỗi lần cào gây thêm 1 sát thương", "Mỗi lần cào gây thêm 2 sát thương");
        public static readonly AbilityDef SpareThread = new AbilityDef("Chỉ thừa", AbilityTier.Common, AbilityEffect.SpareThread, 4, 8,
            "Zombie ở ô trên cùng hàng trước có thêm 4 máu", "Zombie ở ô trên cùng hàng trước có thêm 8 máu");
        /// <summary>Amount là sát thương cộng thêm mỗi đòn. Ra đòn thêm 1 lần thì cấp nào cũng có.</summary>
        public static readonly AbilityDef Hunger = new AbilityDef("Bầy đói", AbilityTier.Rare, AbilityEffect.Hunger, 0, 1,
            "Zombie có Thân gầy ra đòn 2 lần khi đến lượt", "Zombie có Thân gầy ra đòn 2 lần khi đến lượt, mỗi đòn thêm 1 sát thương")
        {
            EvolvesWith = PartCatalog.ArmClaw, EvolvedName = "Đại đói", EvolvedText = "Zombie có Thân gầy ra đòn 2 lần, mạnh thêm 1. Mỗi địch chết gọi một Zombie mồi vào ô trống"
        };
        public static readonly AbilityDef Funeral = new AbilityDef("Tang lễ", AbilityTier.Rare, AbilityEffect.Funeral, 2, 4,
            "Khi một zombie chết, đồng đội ít máu nhất hồi 2 máu", "Khi một zombie chết, đồng đội ít máu nhất hồi 4 máu");
        public static readonly AbilityDef Fuse = new AbilityDef("Ngòi nổ", AbilityTier.Rare, AbilityEffect.Fuse, 1, 1,
            "Zombie chết gây 1 sát thương lên một địch hàng trước", "Zombie chết gây 1 sát thương lên cả hàng trước")
        {
            EvolvesWith = PartCatalog.TorsoFat, EvolvedName = "Chuỗi xác nổ", EvolvedText = "Zombie hay địch chết đều gây 1 sát thương lên cả hàng trước của địch"
        };
        /// <summary>Amount là số con được sống lại mỗi trận.</summary>
        public static readonly AbilityDef RiseAgain = new AbilityDef("Dậy lần nữa", AbilityTier.Epic, AbilityEffect.RiseAgain, 1, 2,
            "Zombie đầu tiên chết trong trận sống lại với 1 máu", "Hai zombie đầu tiên chết trong trận sống lại với 1 máu")
        {
            EvolvesWith = PartCatalog.HeadNurse, EvolvedName = "Nghĩa địa bất tử", EvolvedText = "Hai zombie đầu tiên chết trong trận sống lại với đầy máu"
        };
        /// <summary>Amount là máu thêm cho mỗi zombie đang có combo.</summary>
        public static readonly AbilityDef TwoFaced = new AbilityDef("Xác hai lòng", AbilityTier.Rare, AbilityEffect.TwoFaced, 3, 6,
            "Zombie đang có combo thêm 3 máu", "Zombie đang có combo thêm 6 máu");
        /// <summary>Amount là số lần mỗi vòng.</summary>
        public static readonly AbilityDef NerveLink = new AbilityDef("Thần kinh chung", AbilityTier.Epic, AbilityEffect.NerveLink, 1, 2,
            "Một lần mỗi vòng, khi một đầu có điều kiện ra đòn thì zombie ô bên cạnh cũng ra đòn", "Hai lần mỗi vòng, khi một đầu có điều kiện ra đòn thì zombie ô bên cạnh cũng ra đòn");
        /// <summary>Amount là Thịt cộng thêm mỗi trận.</summary>
        public static readonly AbilityDef BloodPact = new AbilityDef("Khế ước máu", AbilityTier.Epic, AbilityEffect.BloodPact, 5, 8,
            "Thêm 5 Thịt mỗi trận, nhưng thua 2 trận là hết run", "Thêm 8 Thịt mỗi trận, nhưng thua 2 trận là hết run");

        public static readonly IReadOnlyList<AbilityDef> All = new[]
        {
            ToxicGas, ThickSkin, DirtyClaws, SpareThread, Hunger, Funeral, Fuse, RiseAgain, TwoFaced, NerveLink, BloodPact
        };

        public static AbilityDef Find(string name) => All.FirstOrDefault(a => a.Name == name);
    }

    /// <summary>Các khả năng người chơi đang có trong run, kèm cấp.</summary>
    public sealed class AbilitySet
    {
        public static readonly AbilitySet None = new AbilitySet();

        readonly Dictionary<AbilityDef, int> levels = new Dictionary<AbilityDef, int>();
        readonly List<AbilityDef> owned = new List<AbilityDef>();
        readonly HashSet<AbilityDef> evolved = new HashSet<AbilityDef>();

        /// <summary>Ghi một thẻ hai lần thì được cấp 2.</summary>
        public AbilitySet(params AbilityDef[] abilities)
        {
            foreach (var ability in abilities) Add(ability);
        }

        public IReadOnlyList<AbilityDef> Owned => owned;

        /// <summary>Máu mọi zombie bị bớt vì cơ thể khởi đầu.</summary>
        public int HpPenalty;

        public int LevelOf(AbilityDef ability) => levels.TryGetValue(ability, out int level) ? level : 0;

        public bool CanTake(AbilityDef ability) => LevelOf(ability) < AbilityDef.MaxLevel;

        public void Add(AbilityDef ability)
        {
            if (!CanTake(ability)) return;
            if (LevelOf(ability) == 0) owned.Add(ability);
            levels[ability] = LevelOf(ability) + 1;
        }

        public bool IsEvolved(AbilityDef ability) => evolved.Contains(ability);

        /// <summary>Thẻ cấp 2 và có đúng bộ phận còn hoạt động trong bầy thì tiến hóa được.</summary>
        public bool CanEvolve(AbilityDef ability, IEnumerable<ZombieBuild> squad) =>
            ability.EvolvesWith != null && LevelOf(ability) == AbilityDef.MaxLevel && !IsEvolved(ability) &&
            squad.Any(z => z.IsComplete && ZombieBuild.AllSlots.Any(s => z.Works(s) && z[s].Base == ability.EvolvesWith));

        public void Evolve(AbilityDef ability) => evolved.Add(ability);

        public string NameOf(AbilityDef ability) =>
            IsEvolved(ability) ? ability.EvolvedName : LevelOf(ability) > 1 ? $"{ability.Name} {LevelOf(ability)}" : ability.Name;

        public string Describe(AbilityDef ability)
        {
            var text = ability.DescriptionAt(LevelOf(ability));
            if (IsEvolved(ability)) return ability.EvolvedText;
            return ability.EvolvesWith != null && LevelOf(ability) == AbilityDef.MaxLevel ? $"{text}. Có {ability.EvolvesWith.Name} thì tiến hóa" : text;
        }

        /// <summary>Con số của khả năng ở cấp đang có, 0 nếu chưa có.</summary>
        public int AmountOf(AbilityDef ability) => LevelOf(ability) == 0 ? 0 : ability.AmountAt(LevelOf(ability));

        /// <summary>Máu tối đa của zombie khi tính cả khả năng. Ô 0 là ô trên cùng hàng trước.</summary>
        public int MaxHpOf(ZombieBuild build, int slot)
        {
            if (build.MaxHp == 0) return 0;
            int hp = build.MaxHp + AmountOf(AbilityCatalog.ThickSkin) + (slot == 0 ? AmountOf(AbilityCatalog.SpareThread) : 0);
            if (LevelOf(AbilityCatalog.TwoFaced) > 0 && build.Combos.Count > 0) hp += AmountOf(AbilityCatalog.TwoFaced);
            return System.Math.Max(1, hp - HpPenalty);
        }

        public bool IsHungry(ZombieBuild build) =>
            LevelOf(AbilityCatalog.Hunger) > 0 && build[SewSlot.Torso]?.Base == PartCatalog.TorsoThin;

        /// <summary>Đòn của một Tay trên zombie này sau khi cộng khả năng.</summary>
        public Strike Boost(Strike strike, ZombieBuild build)
        {
            int bonus = 0;
            int bleed = strike.Target == StrikeTarget.FrontRow && IsEvolved(AbilityCatalog.ToxicGas) ? 1 : 0;
            if (strike.Target == StrikeTarget.FrontRow) bonus += AmountOf(AbilityCatalog.ToxicGas);
            if (strike.IsClaw) bonus += AmountOf(AbilityCatalog.DirtyClaws);
            if (strike.IsAttack && IsHungry(build)) bonus += AmountOf(AbilityCatalog.Hunger);
            return bonus + bleed == 0 ? strike : strike.With(strike.Amount + bonus, strike.Hits, bleed);
        }
    }
}
