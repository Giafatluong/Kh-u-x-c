using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    public enum ComboEffect { Damage, Repeat, HealMore, Block, Bleed, DrinkBlood }

    /// <summary>Đúng một bộ Đầu, Thân, Tay trên cùng một zombie thì riêng con đó được thưởng.</summary>
    public sealed class ComboDef
    {
        public readonly string Name;
        public readonly PartDef[] Parts;
        public readonly ComboEffect Effect;
        public readonly int Amount;
        public readonly string Description;

        public ComboDef(string name, PartDef head, PartDef torso, PartDef arm, ComboEffect effect, int amount, string description)
        {
            Name = name;
            Parts = new[] { head, torso, arm };
            Effect = effect;
            Amount = amount;
            Description = description;
        }

        /// <summary>Zombie có món này và còn dùng được. Bản cấp 2 cũng tính.</summary>
        public static bool Has(ZombieBuild build, PartDef part)
        {
            foreach (var slot in ZombieBuild.AllSlots)
                if (build[slot]?.Base == part && build.Works(slot)) return true;
            return false;
        }

        public int CountIn(ZombieBuild build) => Parts.Count(p => Has(build, p));

        /// <summary>Gen Lai tạp cho thiếu một món.</summary>
        public static int NeededBy(ZombieBuild build) => build.HasGene(GeneEffect.Hybrid) ? 2 : 3;

        public bool IsOn(ZombieBuild build) => build.IsComplete && CountIn(build) >= NeededBy(build);
    }

    /// <summary>Mọi combo. Mỗi Đầu, Thân, Tay thuộc nhiều nhất một combo. Muốn đổi bộ hay thưởng thì sửa ở đây.</summary>
    public static class ComboCatalog
    {
        public static readonly ComboDef Sharpshooter = new ComboDef("Thiện xạ", PartCatalog.HeadNormal, PartCatalog.TorsoNormal, PartCatalog.ArmGun,
            ComboEffect.Damage, 1, "Mỗi đòn mạnh thêm 1");
        public static readonly ComboDef MadDog = new ComboDef("Chó điên", PartCatalog.HeadDog, PartCatalog.TorsoBeast, PartCatalog.ArmTalon,
            ComboEffect.Repeat, 1, "Đầu có điều kiện kích hoạt thì ra đòn 2 lần");
        public static readonly ComboDef LastShift = new ComboDef("Ca trực cuối", PartCatalog.HeadNurse, PartCatalog.TorsoMedic, PartCatalog.ArmSyringe,
            ComboEffect.HealMore, 2, "Mỗi lần nó hồi máu, cho mình hay đồng đội, được thêm 2");
        public static readonly ComboDef Breachers = new ComboDef("Đội phá cửa", PartCatalog.HeadSoldier, PartCatalog.TorsoPolice, PartCatalog.ArmBomb,
            ComboEffect.Block, 2, "Chặn 2 đòn đầu tiên trúng nó");
        public static readonly ComboDef SpikedFlesh = new ComboDef("Gai thịt", PartCatalog.HeadCrushed, PartCatalog.TorsoFat, PartCatalog.ArmClaw,
            ComboEffect.Damage, 2, "Mỗi đòn mạnh thêm 2");
        public static readonly ComboDef PlagueNest = new ComboDef("Ổ dịch", PartCatalog.HeadHooded, PartCatalog.TorsoRotting, PartCatalog.ArmRot,
            ComboEffect.Bleed, 2, "Địch trúng đòn mất thêm 2 máu cuối mỗi vòng");
        public static readonly ComboDef HungryWolf = new ComboDef("Sói đói", PartCatalog.HeadWolf, PartCatalog.TorsoThin, PartCatalog.ArmHook,
            ComboEffect.Repeat, 1, "Đầu có điều kiện kích hoạt thì ra đòn 2 lần");
        public static readonly ComboDef Surgery = new ComboDef("Phòng mổ", PartCatalog.HeadDoctor, PartCatalog.TorsoSoldier, PartCatalog.ArmSaw,
            ComboEffect.DrinkBlood, 1, "Hồi máu bằng sát thương vừa gây");

        public static readonly IReadOnlyList<ComboDef> All = new[]
        {
            Sharpshooter, MadDog, LastShift, Breachers, SpikedFlesh, PlagueNest, HungryWolf, Surgery
        };

        /// <summary>Combo cần món này, null nếu không có.</summary>
        public static ComboDef Of(PartDef part) => All.FirstOrDefault(c => c.Parts.Contains(part.Base));

        /// <summary>Tổng Amount của các combo loại này mà zombie đang có.</summary>
        public static int AmountOn(ZombieBuild build, ComboEffect effect)
        {
            int amount = 0;
            foreach (var combo in build.Combos)
                if (combo.Effect == effect) amount += combo.Amount;
            return amount;
        }
    }
}
