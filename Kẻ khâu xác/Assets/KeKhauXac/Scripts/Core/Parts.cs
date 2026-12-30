using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    public enum PartKind { Head, Torso, Arm, Leg, Gene, Brain }

    /// <summary>Khi nào một con ra đòn.</summary>
    public enum Trigger { OnTurn, OnBattleStart, OnAllyDeath, OnHit, OnDeath, OnEnemyDeath, OnAllyHealed }

    public enum StrikeTarget { FrontOne, FrontRow, BackOne, WeakestAlly, Healthiest, MostGenes, EmptySlot }

    /// <summary>Thứ tự hành động trong một vòng.</summary>
    public enum TurnOrder { First, Normal, Last }

    public enum GeneEffect { None, TwoHeads, ExtraArm, Giant, Split, Parasite, Hybrid, Unstable, TwoBrains, TwoTorsos, FourLegs }

    /// <summary>Não chọn mục tiêu thay cho Tay.</summary>
    public enum BrainEffect { None, Hound, Butcher, Hunter, Soldier, Avenger }

    /// <summary>Hệ của Đầu, Thân, Tay. Đủ 3 bộ phận cùng hệ trên sân thì được thưởng, xem Families.</summary>
    public enum Family { None, Rot, Army, Medic, Beast }

    /// <summary>Một kiểu ra đòn, dùng chung cho Tay của zombie và đòn của địch.</summary>
    public sealed class Strike
    {
        public readonly StrikeTarget Target;
        public readonly int Amount;
        public readonly int Hits;
        public readonly bool IsClaw;
        /// <summary>Đòn của địch trúng phải yếu đi bấy nhiêu tới hết trận.</summary>
        public readonly int Weaken;
        /// <summary>Địch trúng phải mất thêm bấy nhiêu máu cuối mỗi vòng, cộng dồn.</summary>
        public readonly int Bleed;
        /// <summary>Kéo địch hàng sau trúng phải lên hàng trước.</summary>
        public readonly bool Pulls;

        public Strike(StrikeTarget target, int amount, int hits = 1, bool isClaw = false, int weaken = 0, int bleed = 0, bool pulls = false)
        {
            Bleed = bleed;
            Pulls = pulls;
            IsClaw = isClaw;
            Weaken = weaken;
            Target = target;
            Amount = amount;
            Hits = hits;
        }

        public bool IsHeal => Target == StrikeTarget.WeakestAlly;

        /// <summary>Tay đào mộ: gọi Zombie mồi, Amount là cấp của Thân gầy trên con mồi.</summary>
        public bool IsDig => Target == StrikeTarget.EmptySlot;
        /// <summary>Đòn gây sát thương, được cộng trừ sát thương và do Não chọn mục tiêu.</summary>
        public bool IsAttack => !IsHeal && !IsDig;

        public Strike With(int amount, int hits, int extraBleed = 0) => new Strike(Target, amount, hits, IsClaw, Weaken, Bleed + extraBleed, Pulls);

        public string Describe(params BrainEffect[] brains)
        {
            var text = IsAttack && brains.Length > 0 ? DescribeAimed(string.Join(" và ", brains.Select(AimOf))) : DescribeDefault();
            if (Weaken > 0) text += $", làm đòn của nó yếu đi {Weaken}";
            if (Bleed > 0) text += $", làm {(Target == StrikeTarget.FrontRow ? "chúng" : "nó")} mất {Bleed} máu cuối mỗi vòng";
            return Pulls ? text + ", kéo nó lên hàng trước" : text;
        }

        static string AimOf(BrainEffect brain)
        {
            switch (brain)
            {
                case BrainEffect.Hound: return "địch ít máu nhất";
                case BrainEffect.Butcher: return "địch nhiều máu nhất";
                case BrainEffect.Hunter: return "một địch hàng sau";
                case BrainEffect.Soldier: return "địch mà đồng đội vừa đánh (thêm 1)";
                default: return "địch vừa đánh phe mình";
            }
        }

        string DescribeAimed(string aim)
        {
            if (Target == StrikeTarget.FrontRow) return $"gây {Amount} sát thương lên cả hàng của {aim}";
            return Hits > 1 ? $"cào {Hits} lần vào {aim}, mỗi lần {Amount} sát thương" : $"gây {Amount} sát thương lên {aim}";
        }

        string DescribeDefault()
        {
            switch (Target)
            {
                case StrikeTarget.EmptySlot: return $"gọi một Zombie mồi {ZombieBuild.Bait(Amount).MaxHp} máu vào ô trống";
                case StrikeTarget.MostGenes: return $"gây {Amount} sát thương lên con nhiều gen nhất";
                case StrikeTarget.FrontRow: return $"gây {Amount} sát thương lên cả hàng trước";
                case StrikeTarget.BackOne: return $"gây {Amount} sát thương lên một địch hàng sau";
                case StrikeTarget.Healthiest: return $"gây {Amount} sát thương lên con nhiều máu nhất";
                case StrikeTarget.WeakestAlly: return $"hồi {Amount} máu cho đồng đội ít máu nhất";
                default:
                    return Hits > 1
                        ? $"cào {Hits} lần, mỗi lần {Amount} sát thương"
                        : $"gây {Amount} sát thương lên một địch hàng trước";
            }
        }
    }

    public sealed class PartDef
    {
        public string Id;
        public string Name;
        /// <summary>Tên rút gọn, dùng để đặt tên cho zombie.</summary>
        public string Short;
        public string Description;
        public PartKind Kind;

        // Đầu
        public Trigger Trigger;
        public bool DoubleFirstTurn;

        // Thân, và máu cộng thêm của Chân
        public int Hp;
        public int Armor;
        public int Regen;
        /// <summary>Thân thú: Tay gây thêm sát thương.</summary>
        public int ArmBonus;
        /// <summary>Thân lính: đứng hàng trước thì đỡ đòn thay con phía sau.</summary>
        public bool Guards;
        /// <summary>Thân phân hủy: kẻ giết nó mất bấy nhiêu máu.</summary>
        public int DeathSting;

        // Tay
        public Strike Strike;

        // Chân
        public TurnOrder Order = TurnOrder.Normal;
        public bool DodgeFirstHit;
        /// <summary>Chân rết: thêm một lần ra đòn ở vòng đầu.</summary>
        public bool ExtraFirstRound;
        /// <summary>Chân lò xo: ra đòn xong thì nhảy sang ô trước hoặc sau nếu trống.</summary>
        public bool JumpsAfterStrike;

        // Gen
        public GeneEffect Gene;

        // Não
        public BrainEffect Brain;

        /// <summary>Độ bền lúc còn mới. 0 là không mòn, như Thân và Gen.</summary>
        public int Durability;
        public Family Family;
        /// <summary>Chỉ rơi ra từ địch, cửa hàng không bán.</summary>
        public bool NotSold;

        /// <summary>Bản cấp 2, null nếu không ghép cấp được.</summary>
        public PartDef Upgraded { get; internal set; }
        PartDef original;
        /// <summary>Bản cấp 1 của bộ phận này, là chính nó nếu đang ở cấp 1.</summary>
        public PartDef Base { get => original ?? this; internal set => original = value; }
        public bool IsUpgraded => original != null;

        internal PartDef Copy() => (PartDef)MemberwiseClone();
    }

    /// <summary>
    /// Toàn bộ bộ phận của bản thử. Muốn cân bằng lại thì sửa số ở đây.
    /// </summary>
    public static class PartCatalog
    {
        // Đầu
        public static readonly PartDef HeadNormal = Head("head_normal", "Đầu thường", "Zombie", Trigger.OnTurn, "Ra đòn khi đến lượt", durability: 3);
        public static readonly PartDef HeadDog = Head("head_dog", "Đầu chó", "Chó", Trigger.OnBattleStart, "Ra đòn khi vào trận", Family.Beast);
        public static readonly PartDef HeadNurse = Head("head_nurse", "Đầu y tá", "Y tá", Trigger.OnAllyDeath, "Ra đòn khi một đồng đội chết", Family.Medic);
        public static readonly PartDef HeadSoldier = Head("head_soldier", "Đầu lính", "Lính", Trigger.OnTurn, "Ra đòn khi đến lượt, lượt đầu ra đòn 2 lần", Family.Army, true);
        public static readonly PartDef HeadCrushed = Head("head_crushed", "Đầu nát", "Xác nát", Trigger.OnHit, "Ra đòn khi bị đánh trúng", Family.Rot);
        public static readonly PartDef HeadHooded = Head("head_hooded", "Đầu trùm đầu", "Trùm đầu", Trigger.OnDeath, "Ra đòn khi chính nó chết", Family.Rot);
        public static readonly PartDef HeadWolf = Head("head_wolf", "Đầu sói", "Sói", Trigger.OnEnemyDeath, "Ra đòn khi một kẻ địch chết", Family.Beast);
        public static readonly PartDef HeadDoctor = Head("head_doctor", "Đầu bác sĩ", "Bác sĩ", Trigger.OnAllyHealed, "Ra đòn khi một đồng đội được hồi máu", Family.Medic);

        // Thân
        public static readonly PartDef TorsoThin = Torso("torso_thin", "Thân gầy", 2, "2 máu");
        public static readonly PartDef TorsoNormal = Torso("torso_normal", "Thân thường", 4, "4 máu");
        public static readonly PartDef TorsoFat = Torso("torso_fat", "Thân béo", 8, "8 máu", Family.Rot);
        public static readonly PartDef TorsoPolice = Torso("torso_police", "Thân cảnh sát", 4, "4 máu, giảm 1 sát thương mỗi đòn", Family.Army, armor: 1);
        public static readonly PartDef TorsoMedic = Torso("torso_medic", "Thân y tế", 5, "5 máu, hồi 1 máu cuối mỗi vòng", Family.Medic, regen: 1);
        public static readonly PartDef TorsoBeast = new PartDef
        {
            Id = "torso_beast", Name = "Thân thú", Kind = PartKind.Torso, Family = Family.Beast, Hp = 3, ArmBonus = 1,
            Description = "3 máu, Tay gây thêm 1 sát thương"
        };
        public static readonly PartDef TorsoSoldier = new PartDef
        {
            Id = "torso_soldier", Name = "Thân lính", Kind = PartKind.Torso, Family = Family.Army, Hp = 6, Guards = true,
            Description = "6 máu, đứng hàng trước thì đỡ đòn thay con phía sau"
        };
        public static readonly PartDef TorsoRotting = new PartDef
        {
            Id = "torso_rotting", Name = "Thân phân hủy", Kind = PartKind.Torso, Family = Family.Rot, Hp = 5, DeathSting = 2,
            Description = "5 máu, kẻ giết nó mất 2 máu"
        };

        // Tay
        public static readonly PartDef ArmClaw = Arm("arm_claw", "Tay cào", "cào", new Strike(StrikeTarget.FrontOne, 2, isClaw: true), durability: 3);
        public static readonly PartDef ArmBomb = Arm("arm_bomb", "Tay bom", "bom", new Strike(StrikeTarget.FrontRow, 2), Family.Army);
        public static readonly PartDef ArmGun = Arm("arm_gun", "Tay súng", "súng", new Strike(StrikeTarget.BackOne, 3), Family.Army);
        public static readonly PartDef ArmSyringe = Arm("arm_syringe", "Tay kim tiêm", "kim tiêm", new Strike(StrikeTarget.WeakestAlly, 3), Family.Medic);
        public static readonly PartDef ArmTalon = Arm("arm_talon", "Tay vuốt", "vuốt", new Strike(StrikeTarget.FrontOne, 1, 2, isClaw: true), Family.Beast);
        /// <summary>Chỉ rơi ra từ Lính cưa.</summary>
        public static readonly PartDef ArmSaw = Arm("arm_saw", "Tay cưa", "cưa", new Strike(StrikeTarget.FrontOne, 2, weaken: 1), notSold: true);
        public static readonly PartDef ArmRot = Arm("arm_rot", "Tay thối", "thối", new Strike(StrikeTarget.FrontOne, 1, bleed: 1), Family.Rot);
        public static readonly PartDef ArmHook = Arm("arm_hook", "Tay móc", "móc", new Strike(StrikeTarget.BackOne, 1, pulls: true), Family.Beast);
        public static readonly PartDef ArmDigger = Arm("arm_digger", "Tay đào mộ", "đào mộ", new Strike(StrikeTarget.EmptySlot, 1), Family.Rot);

        // Chân
        public static readonly PartDef LegDog = new PartDef
        {
            Id = "leg_dog", Name = "Chân chó", Kind = PartKind.Leg, Durability = 2, Order = TurnOrder.First,
            Description = "Hành động trước mọi con khác trong vòng"
        };
        public static readonly PartDef LegSpider = new PartDef
        {
            Id = "leg_spider", Name = "Chân nhện", Kind = PartKind.Leg, Durability = 2, DodgeFirstHit = true,
            Description = "Né đòn đầu tiên trúng nó trong trận"
        };
        public static readonly PartDef LegPillar = new PartDef
        {
            Id = "leg_pillar", Name = "Chân cột", Kind = PartKind.Leg, Durability = 3, Hp = 3, Order = TurnOrder.Last,
            Description = "Thêm 3 máu, hành động cuối vòng"
        };
        public static readonly PartDef LegCentipede = new PartDef
        {
            Id = "leg_centipede", Name = "Chân rết", Kind = PartKind.Leg, Durability = 2, ExtraFirstRound = true,
            Description = "Ra đòn thêm 1 lần ở vòng đầu tiên"
        };
        public static readonly PartDef LegSpring = new PartDef
        {
            Id = "leg_spring", Name = "Chân lò xo", Kind = PartKind.Leg, Durability = 2, JumpsAfterStrike = true,
            Description = "Ra đòn xong thì nhảy sang ô trước hoặc sau nó, nếu ô đó trống"
        };

        // Gen
        public static readonly PartDef GeneTwoHeads = Gene("gene_two_heads", "Hai đầu", GeneEffect.TwoHeads,
            "Thêm một ô Đầu. Tật: đòn đầu tiên mỗi vòng chọn mục tiêu ngẫu nhiên");
        public static readonly PartDef GeneExtraArm = Gene("gene_extra_arm", "Đa chi", GeneEffect.ExtraArm,
            "Thêm một ô Tay, dùng cả hai. Tật: giảm 2 máu tối đa");
        public static readonly PartDef GeneGiant = Gene("gene_giant", "Khổng lồ", GeneEffect.Giant,
            "Gấp đôi máu tối đa. Tật: hành động cuối vòng");
        public static readonly PartDef GeneSplit = Gene("gene_split", "Phân đôi", GeneEffect.Split,
            "Chết thì tách thành 2 Zombie mồi nếu còn ô trống. Tật: mỗi đòn yếu đi 1");
        public static readonly PartDef GeneParasite = Gene("gene_parasite", "Ký sinh", GeneEffect.Parasite,
            "Hồi máu bằng sát thương vừa gây. Tật: mất 1 máu cuối mỗi vòng");
        public static readonly PartDef GeneHybrid = Gene("gene_hybrid", "Lai tạp", GeneEffect.Hybrid,
            "Tính là có 1 bộ phận của mỗi hệ. Tật: không thể hồi máu");
        public static readonly PartDef GeneUnstable = Gene("gene_unstable", "Bất ổn", GeneEffect.Unstable,
            "Mỗi đòn mạnh thêm 2. Tật: vào trận thì Đầu biến thành một loại ngẫu nhiên");
        public static readonly PartDef GeneTwoBrains = Gene("gene_two_brains", "Hai não", GeneEffect.TwoBrains,
            "Thêm một ô Não, đánh mục tiêu của cả hai. Tật: mỗi đòn yếu đi 1");
        public static readonly PartDef GeneTwoTorsos = Gene("gene_two_torsos", "Hai thân", GeneEffect.TwoTorsos,
            "Thêm một ô Thân, cộng cả hai. Tật: chiếm cả ô trước và ô sau");
        public static readonly PartDef GeneFourLegs = Gene("gene_four_legs", "Bốn chân", GeneEffect.FourLegs,
            "Thêm một ô Chân. Tật: đòn trúng cả hàng làm nó mất thêm 1 máu");

        // Não
        public static readonly PartDef BrainHound = Brain("brain_hound", "Não chó săn", BrainEffect.Hound, "Đánh địch ít máu nhất");
        public static readonly PartDef BrainButcher = Brain("brain_butcher", "Não đồ tể", BrainEffect.Butcher, "Đánh địch nhiều máu nhất");
        public static readonly PartDef BrainHunter = Brain("brain_hunter", "Não thợ săn", BrainEffect.Hunter, "Đánh địch hàng sau, nếu còn");
        public static readonly PartDef BrainSoldier = Brain("brain_soldier", "Não lính", BrainEffect.Soldier, "Đánh địch mà đồng đội vừa đánh, thêm 1 sát thương");
        public static readonly PartDef BrainAvenger = Brain("brain_avenger", "Não báo thù", BrainEffect.Avenger, "Đánh địch vừa đánh trúng phe mình");

        /// <summary>Mọi bộ phận cấp 1. Bản cấp 2 lấy qua PartDef.Upgraded.</summary>
        public static readonly IReadOnlyList<PartDef> All = new[]
        {
            HeadNormal, HeadDog, HeadNurse, HeadSoldier, HeadCrushed,
            TorsoThin, TorsoNormal, TorsoFat, TorsoPolice, TorsoMedic,
            ArmClaw, ArmBomb, ArmGun, ArmSyringe, ArmTalon,
            LegDog, LegSpider, LegPillar,
            GeneTwoHeads, GeneExtraArm, GeneGiant,
            BrainHound, BrainButcher, BrainHunter, BrainSoldier, BrainAvenger,
            ArmSaw,
            HeadHooded, HeadWolf, HeadDoctor,
            TorsoBeast, TorsoSoldier, TorsoRotting,
            ArmRot, ArmHook, ArmDigger,
            LegCentipede, LegSpring,
            GeneSplit, GeneParasite, GeneHybrid, GeneUnstable, GeneTwoBrains, GeneTwoTorsos, GeneFourLegs
        };

        static readonly Dictionary<string, PartDef> byId = new Dictionary<string, PartDef>();

        /// <summary>Tìm theo mã, kể cả bản cấp 2. Null nếu không có, ví dụ file lưu từ bản game khác.</summary>
        public static PartDef Find(string id) => id != null && byId.TryGetValue(id, out var part) ? part : null;

        static PartCatalog()
        {
            foreach (var part in All)
                if (part.Kind == PartKind.Head || part.Kind == PartKind.Torso || part.Kind == PartKind.Arm) part.Upgraded = Upgrade(part);
            foreach (var part in All)
            {
                byId[part.Id] = part;
                if (part.Upgraded != null) byId[part.Upgraded.Id] = part.Upgraded;
            }
        }

        /// <summary>Cấp 2: Đầu kích hoạt thêm một lần mỗi trận, Thân thêm 50% máu, Tay thêm 1 chỉ số.</summary>
        static PartDef Upgrade(PartDef part)
        {
            var better = part.Copy();
            better.Base = part;
            better.Id = part.Id + "_2";
            better.Name = part.Name + " 2";
            if (part.Kind == PartKind.Head) better.Description = part.Description + ", thêm 1 lần mỗi trận";
            else if (part.Kind == PartKind.Torso)
            {
                better.Hp = (part.Hp * 3 + 1) / 2;
                better.Description = part.Description.Replace($"{part.Hp} máu", $"{better.Hp} máu");
            }
            else
            {
                // Tay cào nhiều lần thì thêm một lần cào, tay khác thì mạnh thêm 1.
                better.Strike = part.Strike.Hits > 1 ? part.Strike.With(part.Strike.Amount, part.Strike.Hits + 1) : part.Strike.With(part.Strike.Amount + 1, 1);
                better.Description = TextUtil.Capitalize(better.Strike.Describe());
            }
            return better;
        }

        static PartDef Head(string id, string name, string shortName, Trigger trigger, string description, Family family = Family.None, bool doubleFirst = false, int durability = 2) =>
            new PartDef { Family = family, Durability = durability, Id = id, Name = name, Short = shortName, Kind = PartKind.Head, Trigger = trigger, DoubleFirstTurn = doubleFirst, Description = description };

        static PartDef Torso(string id, string name, int hp, string description, Family family = Family.None, int armor = 0, int regen = 0) =>
            new PartDef { Family = family, Id = id, Name = name, Kind = PartKind.Torso, Hp = hp, Armor = armor, Regen = regen, Description = description };

        static PartDef Arm(string id, string name, string shortName, Strike strike, Family family = Family.None, int durability = 2, bool notSold = false) =>
            new PartDef { Family = family, Durability = durability, NotSold = notSold, Id = id, Name = name, Short = shortName, Kind = PartKind.Arm, Strike = strike, Description = TextUtil.Capitalize(strike.Describe()) };

        static PartDef Gene(string id, string name, GeneEffect effect, string description) =>
            new PartDef { Id = id, Name = name, Kind = PartKind.Gene, Gene = effect, Description = description };

        static PartDef Brain(string id, string name, BrainEffect effect, string description) =>
            new PartDef { Id = id, Name = name, Kind = PartKind.Brain, Brain = effect, Durability = 1, Description = description };
    }

    /// <summary>Thưởng khi đủ 3 bộ phận cùng hệ trong cả bầy. Bộ phận đã hỏng thì không tính.</summary>
    public static class Families
    {
        public const int Needed = 3;
        public static readonly Family[] All = { Family.Rot, Family.Army, Family.Medic, Family.Beast };

        public static int Count(IEnumerable<ZombieBuild> squad, Family family, AbilitySet abilities = null)
        {
            int extra = (abilities ?? AbilitySet.None).AmountOf(AbilityCatalog.TwoFaced);
            return squad.Where(z => z != null && z.IsComplete).Sum(z => z.CountOf(family) + (z[SewSlot.Torso].Family == family ? extra : 0));
        }

        public static HashSet<Family> ActiveIn(IEnumerable<ZombieBuild> squad, AbilitySet abilities = null)
        {
            var zombies = squad.ToList();
            return new HashSet<Family>(All.Where(f => Count(zombies, f, abilities) >= Needed));
        }

        public static string NameOf(Family family)
        {
            switch (family)
            {
                case Family.Rot: return "Thối rữa";
                case Family.Army: return "Quân đội";
                case Family.Medic: return "Y tế";
                case Family.Beast: return "Thú hoang";
                default: return "Không hệ";
            }
        }

        public static string BonusOf(Family family)
        {
            switch (family)
            {
                case Family.Rot: return "Mọi địch mất 1 máu cuối mỗi vòng";
                case Family.Army: return "Mỗi zombie chặn đòn đầu tiên trúng nó";
                case Family.Medic: return "Mỗi lần hồi máu được thêm 1";
                default: return "Hiệu ứng khi vào trận chạy 2 lần";
            }
        }
    }

    public static class TextUtil
    {
        public static string Capitalize(string s) =>
            string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        public static string NameOf(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Head: return "Đầu";
                case PartKind.Torso: return "Thân";
                case PartKind.Arm: return "Tay";
                case PartKind.Leg: return "Chân";
                case PartKind.Brain: return "Não";
                default: return "Gen";
            }
        }
    }
}
