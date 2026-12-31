using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>Các ô trên lá bài. Các ô có số 2, trừ Gene2, chỉ mở khi có gen tương ứng.</summary>
    public enum SewSlot { Head, Torso, Arm, Leg, Gene1, Gene2, Head2, Arm2, Brain, Torso2, Brain2 }

    /// <summary>Một bộ phận cụ thể: loại gì và còn bao nhiêu độ bền.</summary>
    public readonly struct Piece : IEquatable<Piece>
    {
        public readonly PartDef Part;
        public readonly int Durability;

        public Piece(PartDef part, int durability)
        {
            Part = part;
            Durability = durability;
        }

        public Piece(PartDef part) : this(part, part.Durability) { }

        public bool IsWorn => Durability < Part.Durability;
        public bool Equals(Piece other) => Part == other.Part && Durability == other.Durability;
        public override bool Equals(object other) => other is Piece piece && Equals(piece);
        public override int GetHashCode() => Part.GetHashCode() * 31 + Durability;
    }

    /// <summary>Một zombie đang được khâu: ô nào đang mang bộ phận nào.</summary>
    public sealed class ZombieBuild
    {
        public static readonly SewSlot[] AllSlots = (SewSlot[])Enum.GetValues(typeof(SewSlot));

        readonly PartDef[] parts = new PartDef[AllSlots.Length];
        readonly int[] durability = new int[AllSlots.Length];

        /// <summary>Luật của Bác sĩ điên: ô Tay thứ hai luôn mở, không cần gen.</summary>
        public bool NaturalSecondArm;

        public ZombieBuild() { }

        /// <summary>Zombie mồi được gọi ra giữa trận.</summary>
        public static ZombieBuild Bait(int level = 1) =>
            new ZombieBuild(PartCatalog.HeadNormal, level > 1 ? PartCatalog.TorsoThin.Upgraded : PartCatalog.TorsoThin, PartCatalog.ArmClaw) { isBait = true };

        bool isBait;

        public ZombieBuild(PartDef head, PartDef torso, PartDef arm)
        {
            Put(SewSlot.Head, new Piece(head));
            Put(SewSlot.Torso, new Piece(torso));
            Put(SewSlot.Arm, new Piece(arm));
        }

        public PartDef this[SewSlot slot] => parts[(int)slot];

        public int DurabilityOf(SewSlot slot) => durability[(int)slot];

        /// <summary>Bộ phận còn hoạt động: có đó và chưa hỏng. Thân và Gen không mòn.</summary>
        public bool Works(SewSlot slot) => this[slot] != null && (this[slot].Durability == 0 || DurabilityOf(slot) > 0);

        public bool IsBroken(SewSlot slot) => this[slot] != null && !Works(slot);
        public bool IsWorn(SewSlot slot) => this[slot] != null && DurabilityOf(slot) < this[slot].Durability;

        /// <summary>Trừ độ bền, trả về số độ bền thật sự mất.</summary>
        public int Wear(SewSlot slot, int amount)
        {
            int lost = Math.Min(DurabilityOf(slot), amount);
            durability[(int)slot] -= lost;
            combos = null;
            return lost;
        }

        public void Repair(SewSlot slot, int amount)
        {
            combos = null;
            if (this[slot] != null) durability[(int)slot] = Math.Min(this[slot].Durability, DurabilityOf(slot) + amount);
        }

        /// <summary>Các combo đang có tác dụng trên con này.</summary>
        public IReadOnlyList<ComboDef> Combos => combos ??= ComboCatalog.All.Where(c => c.IsOn(this)).ToList();
        // Nhớ lại vì trận đấu hỏi liên tục. Chỗ nào đổi bộ phận hay độ bền thì xóa.
        IReadOnlyList<ComboDef> combos;

        /// <summary>Gen Hai thân: chiếm cả ô trước và ô sau.</summary>
        public bool IsWide => HasGene(GeneEffect.TwoTorsos);

        public bool IsEmpty => parts.All(p => p == null);

        /// <summary>Đủ Đầu, Thân, Tay thì mới ra trận được.</summary>
        public bool IsComplete => this[SewSlot.Head] != null && this[SewSlot.Torso] != null && this[SewSlot.Arm] != null;

        public bool HasGene(GeneEffect gene) => this[SewSlot.Gene1]?.Gene == gene || this[SewSlot.Gene2]?.Gene == gene;

        public static PartKind KindOf(SewSlot slot)
        {
            switch (slot)
            {
                case SewSlot.Head:
                case SewSlot.Head2: return PartKind.Head;
                case SewSlot.Torso:
                case SewSlot.Torso2: return PartKind.Torso;
                case SewSlot.Arm:
                case SewSlot.Arm2: return PartKind.Arm;
                case SewSlot.Leg: return PartKind.Leg;
                case SewSlot.Brain:
                case SewSlot.Brain2: return PartKind.Brain;
                default: return PartKind.Gene;
            }
        }

        public bool IsOpen(SewSlot slot)
        {
            switch (slot)
            {
                case SewSlot.Head2: return HasGene(GeneEffect.TwoHeads);
                case SewSlot.Arm2: return NaturalSecondArm || HasGene(GeneEffect.ExtraArm);
                case SewSlot.Torso2: return HasGene(GeneEffect.TwoTorsos);
                case SewSlot.Brain2: return HasGene(GeneEffect.TwoBrains);
                default: return true;
            }
        }

        static readonly SewSlot[] ExtraSlots = { SewSlot.Head2, SewSlot.Arm2, SewSlot.Torso2, SewSlot.Brain2 };

        public bool CanSew(SewSlot slot, PartDef part)
        {
            if (part == null || part.Kind != KindOf(slot) || !IsOpen(slot)) return false;
            if (part.Kind != PartKind.Gene) return true;
            var other = slot == SewSlot.Gene1 ? SewSlot.Gene2 : SewSlot.Gene1;
            return this[other] != part;
        }

        /// <summary>Ô hợp lệ cho bộ phận này, ưu tiên ô còn trống. Null nếu không có ô nào.</summary>
        public SewSlot? BestSlotFor(PartDef part)
        {
            SewSlot? occupied = null;
            foreach (var slot in AllSlots)
            {
                if (!CanSew(slot, part)) continue;
                if (this[slot] == null) return slot;
                if (occupied == null) occupied = slot;
            }
            return occupied;
        }

        /// <summary>Khâu bộ phận vào ô và trả về những bộ phận bị tháo ra.</summary>
        public List<Piece> Sew(SewSlot slot, PartDef part) => Sew(slot, new Piece(part));

        public List<Piece> Sew(SewSlot slot, Piece piece)
        {
            var part = piece.Part;
            if (!CanSew(slot, part)) throw new InvalidOperationException($"Không khâu được {part?.Name} vào ô {slot}");
            var removed = new List<Piece>();
            Take(slot, removed);
            Put(slot, piece);
            CloseUnavailableSlots(removed);
            return removed;
        }

        /// <summary>Tháo ô này ra. Tháo gen thì bộ phận mọc thêm cũng rời ra.</summary>
        public List<Piece> Unsew(SewSlot slot)
        {
            var removed = new List<Piece>();
            Take(slot, removed);
            CloseUnavailableSlots(removed);
            return removed;
        }

        void Put(SewSlot slot, Piece piece)
        {
            combos = null;
            parts[(int)slot] = piece.Part;
            durability[(int)slot] = piece.Durability;
        }

        void CloseUnavailableSlots(List<Piece> removed)
        {
            foreach (var slot in ExtraSlots)
                if (!IsOpen(slot)) Take(slot, removed);
        }

        /// <summary>Gen Bất ổn: đổi Đầu trong trận mà giữ nguyên độ bền.</summary>
        internal void ReplaceHead(PartDef head)
        {
            combos = null;
            parts[(int)SewSlot.Head] = head;
        }

        /// <summary>Đặt lại đúng bộ phận và độ bền khi mở run đã lưu.</summary>
        internal void Restore(SewSlot slot, Piece piece) => Put(slot, piece);

        void Take(SewSlot slot, List<Piece> removed)
        {
            if (this[slot] != null) removed.Add(new Piece(this[slot], DurabilityOf(slot)));
            combos = null;
            parts[(int)slot] = null;
            durability[(int)slot] = 0;
        }

        public ZombieBuild Clone()
        {
            var copy = new ZombieBuild { NaturalSecondArm = NaturalSecondArm, isBait = isBait, combos = combos };
            Array.Copy(parts, copy.parts, parts.Length);
            Array.Copy(durability, copy.durability, durability.Length);
            return copy;
        }

        public IEnumerable<PartDef> Heads => Present(SewSlot.Head, SewSlot.Head2);
        public IEnumerable<PartDef> Arms => Present(SewSlot.Arm, SewSlot.Arm2);

        IEnumerable<PartDef> Present(params SewSlot[] slots) => slots.Select(s => this[s]).Where(p => p != null);

        // Bộ phận hỏng thì theo bảng "Mất bộ phận thì sao" của GDD: mất Đầu thì ra đòn khi đến lượt vào mục tiêu
        // ngẫu nhiên, mất Tay thì cắn 1 sát thương, mất Chân thì đi cuối vòng, mất Não thì đánh theo Tay.

        public IEnumerable<PartDef> WorkingHeads => new[] { SewSlot.Head, SewSlot.Head2 }.Where(Works).Select(s => this[s]);
        public bool HeadLost => !WorkingHeads.Any();
        public IEnumerable<PartDef> Torsos => Present(SewSlot.Torso, SewSlot.Torso2);
        public IEnumerable<PartDef> WorkingLegs => new[] { SewSlot.Leg }.Where(Works).Select(s => this[s]);
        public BrainEffect[] Brains => new[] { SewSlot.Brain, SewSlot.Brain2 }.Where(Works).Select(s => this[s].Brain).Distinct().ToArray();

        public IEnumerable<Trigger> Triggers => HeadLost ? new[] { Trigger.OnTurn } : WorkingHeads.Select(h => h.Trigger).Distinct();

        /// <summary>Các đòn của một lần kích hoạt, đã cộng khả năng.</summary>
        public List<Strike> StrikesWith(AbilitySet abilities)
        {
            var strikes = new[] { SewSlot.Arm, SewSlot.Arm2 }.Where(Works).Select(s => abilities.Boost(this[s].Strike, this))
                .Select(s => s.IsAttack ? s.With(s.Amount + Torsos.Sum(t => t.ArmBonus), s.Hits) : s).ToList();
            if (strikes.Count == 0) strikes.Add(new Strike(StrikeTarget.FrontOne, 1));
            int damage = ComboCatalog.AmountOn(this, ComboEffect.Damage), bleed = ComboCatalog.AmountOn(this, ComboEffect.Bleed);
            if (damage + bleed > 0) strikes = strikes.Select(s => s.IsAttack ? s.With(s.Amount + damage, s.Hits, bleed) : s).ToList();

            int change = (HasGene(GeneEffect.Unstable) ? 2 : 0) - (HasGene(GeneEffect.Split) ? 1 : 0) - (HasGene(GeneEffect.TwoBrains) ? 1 : 0);
            return change == 0 ? strikes : strikes.Select(s => s.IsAttack ? s.With(Math.Max(1, s.Amount + change), s.Hits) : s).ToList();
        }

        /// <summary>Cộng máu Thân và Chân, rồi nhân đôi (Khổng lồ), rồi trừ 2 (Đa chi).</summary>
        public int MaxHp
        {
            get
            {
                if (this[SewSlot.Torso] == null) return 0;
                int hp = Torsos.Sum(t => t.Hp) + WorkingLegs.Sum(l => l.Hp);
                if (HasGene(GeneEffect.Giant)) hp *= 2;
                if (HasGene(GeneEffect.ExtraArm)) hp = Math.Max(1, hp - 2);
                return hp;
            }
        }

        /// <summary>Tật của Khổng lồ thắng Chân chó: đã khổng lồ thì luôn đi cuối.</summary>
        public TurnOrder Order
        {
            get
            {
                if (HasGene(GeneEffect.Giant) || IsBroken(SewSlot.Leg)) return TurnOrder.Last;
                return this[SewSlot.Leg]?.Order ?? TurnOrder.Normal;
            }
        }

        public string Name
        {
            get
            {
                if (isBait) return "Zombie mồi";
                if (!IsComplete) return "Chưa khâu xong";
                return $"{this[SewSlot.Head].Short} {string.Join(" ", Arms.Select(a => a.Short))}";
            }
        }

        /// <summary>Mô tả cả con thành một câu, ví dụ "Khi đồng đội chết, gây 2 sát thương lên cả hàng trước".</summary>
        public string Sentence => SentenceWith(AbilitySet.None);

        /// <summary>Câu mô tả với sát thương đã cộng khả năng của run.</summary>
        public string SentenceWith(AbilitySet abilities)
        {
            if (!IsComplete)
            {
                var missing = new[] { SewSlot.Head, SewSlot.Torso, SewSlot.Arm }.Where(s => this[s] == null).Select(SlotName);
                return "Còn thiếu: " + string.Join(", ", missing);
            }

            var when = string.Join(" hoặc ", Triggers.Select(TriggerText));
            var brains = HeadLost ? new BrainEffect[0] : Brains;
            var what = string.Join(", rồi ", StrikesWith(abilities).Select(s => s.Describe(brains)));
            var text = $"{TextUtil.Capitalize(when)}, {what}.";
            foreach (var combo in Combos) text += $" Combo {combo.Name}: {TextUtil.Uncapitalize(combo.Description)}.";
            var broken = AllSlots.Where(IsBroken).Select(s => this[s].Name).ToList();
            if (broken.Count > 0) text = $"Hỏng {string.Join(", ", broken)}. {text}";
            if (HeadLost) text += " Đánh ngẫu nhiên vì mất Đầu.";
            foreach (var head in WorkingHeads.Where(h => h.IsUpgraded)) text += $" {head.Name}: thêm 1 lần mỗi trận.";
            if (WorkingHeads.Any(h => h.DoubleFirstTurn)) text += " Lượt đầu ra đòn 2 lần.";
            if (abilities.IsHungry(this) && Triggers.Contains(Trigger.OnTurn)) text += " Mỗi lượt ra đòn thêm 1 lần.";
            if (Torsos.Any(t => t.Armor > 0)) text += $" Giảm {Torsos.Sum(t => t.Armor)} sát thương mỗi đòn.";
            if (Torsos.Any(t => t.Regen > 0)) text += $" Hồi {Torsos.Sum(t => t.Regen)} máu cuối vòng.";
            if (Torsos.Any(t => t.Guards)) text += " Đỡ đòn thay con phía sau.";
            if (Torsos.Any(t => t.DeathSting > 0)) text += $" Kẻ giết nó mất {Torsos.Sum(t => t.DeathSting)} máu.";
            if (WorkingLegs.Any(l => l.DodgeFirstHit)) text += " Né đòn đầu tiên.";
            if (WorkingLegs.Any(l => l.ExtraFirstRound)) text += " Vòng đầu thêm 1 lần ra đòn.";
            if (WorkingLegs.Any(l => l.JumpsAfterStrike)) text += " Đánh xong thì nhảy ô.";
            if (HasGene(GeneEffect.Split)) text += " Chết thì tách thành 2 mồi.";
            if (HasGene(GeneEffect.Parasite)) text += " Hút máu khi đánh, mất 1 máu cuối vòng.";
            if (HasGene(GeneEffect.Hybrid)) text += " Không hồi máu được.";
            if (HasGene(GeneEffect.Unstable)) text += " Vào trận thì đổi Đầu ngẫu nhiên.";
            if (Order == TurnOrder.First) text += " Hành động trước.";
            if (Order == TurnOrder.Last) text += " Hành động cuối vòng.";
            if (HasGene(GeneEffect.TwoHeads)) text += " Đòn đầu mỗi vòng đánh ngẫu nhiên.";
            return text;
        }

        public static string SlotName(SewSlot slot)
        {
            switch (slot)
            {
                case SewSlot.Head: return "Đầu";
                case SewSlot.Torso: return "Thân";
                case SewSlot.Arm: return "Tay";
                case SewSlot.Leg: return "Chân";
                case SewSlot.Brain: return "Não";
                case SewSlot.Torso2: return "Thân thứ hai";
                case SewSlot.Brain2: return "Não thứ hai";
                case SewSlot.Head2: return "Đầu thứ hai";
                case SewSlot.Arm2: return "Tay thứ hai";
                default: return "Gen";
            }
        }

        public static string TriggerText(Trigger trigger)
        {
            switch (trigger)
            {
                case Trigger.OnBattleStart: return "khi vào trận";
                case Trigger.OnAllyDeath: return "khi đồng đội chết";
                case Trigger.OnHit: return "khi bị đánh trúng";
                case Trigger.OnDeath: return "khi chính nó chết";
                case Trigger.OnEnemyDeath: return "khi một kẻ địch chết";
                case Trigger.OnAllyHealed: return "khi đồng đội được hồi máu";
                default: return "khi đến lượt";
            }
        }
    }
}
