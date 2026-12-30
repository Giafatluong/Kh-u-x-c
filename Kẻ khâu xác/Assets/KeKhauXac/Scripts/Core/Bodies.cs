using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>Cơ thể khởi đầu: đồ mang sẵn và một luật riêng cho cả run.</summary>
    public sealed class BodyDef
    {
        public string Id;
        public string Name;
        public string Rule;
        public string Unlock;
        public PartDef StartPart;
        public int Meat = 10;
        public int ShopSize = 5;
        /// <summary>Số zombie tối đa trong bầy. Xếp vào ô nào cũng được.</summary>
        public int MaxZombies = 6;
        public bool TwoArms;
        public bool TopFrontExtraTurn;
        /// <summary>1 Thịt vá được bấy nhiêu độ bền.</summary>
        public int RepairPerMeat = 1;
        public int HpPenalty;
    }

    /// <summary>Theo bảng ở mục 6 của GDD.</summary>
    public static class BodyCatalog
    {
        public static readonly BodyDef GraveDigger = new BodyDef
        {
            Id = "grave_digger", Name = "Người đào mộ", Rule = "Không có luật riêng, dành cho người mới", Unlock = "Có sẵn"
        };
        public static readonly BodyDef Firefighter = new BodyDef
        {
            Id = "firefighter", Name = "Lính cứu hỏa", Rule = "Mỗi trận chỉ nhận 8 Thịt", Unlock = "Hạ một trùm chặng 1",
            StartPart = PartCatalog.ArmBomb, Meat = 8
        };
        public static readonly BodyDef MadDoctor = new BodyDef
        {
            Id = "mad_doctor", Name = "Bác sĩ điên", Rule = "Bầy chỉ có 3 con, nhưng mỗi zombie có 2 tay", Unlock = "Hạ một trùm chặng 2",
            MaxZombies = 3, TwoArms = true
        };
        public static readonly BodyDef BeastKeeper = new BodyDef
        {
            Id = "beast_keeper", Name = "Người nuôi thú", Rule = "Cửa hàng chỉ bày 4 món", Unlock = "Thắng một run",
            StartPart = PartCatalog.HeadDog, ShopSize = 4
        };
        public static readonly BodyDef Boxer = new BodyDef
        {
            Id = "boxer", Name = "Võ sĩ", Unlock = "Thắng run với 2 cơ thể khác nhau",
            Rule = "Zombie ở ô trên cùng hàng trước ra đòn thêm 1 lần mỗi vòng, nhưng bầy chỉ có 5 con",
            StartPart = PartCatalog.ArmTalon, MaxZombies = 5, TopFrontExtraTurn = true
        };
        public static readonly BodyDef NightNurse = new BodyDef
        {
            Id = "night_nurse", Name = "Y tá trực đêm", Rule = "1 Thịt vá được 2 độ bền, nhưng mọi zombie ít hơn 1 máu", Unlock = "Tìm được một phần cơ thể của bạn",
            StartPart = PartCatalog.HeadNurse, RepairPerMeat = 2, HpPenalty = 1
        };

        public static readonly IReadOnlyList<BodyDef> All = new[] { GraveDigger, Firefighter, MadDoctor, BeastKeeper, NightNurse, Boxer };

        public static BodyDef Find(string id) => All.FirstOrDefault(b => b.Id == id);
    }

    /// <summary>
    /// Phần cơ thể thật của nhân vật, tìm được thì mở một năng lực từ run sau.
    /// Tay trái giấu trong sự kiện nên không đi qua HiddenIn và FoundIn.
    /// </summary>
    public enum HiddenPart { LeftLeg, RightLeg, Heart, RightArm, LeftArm }

    public static class HiddenParts
    {
        public static readonly HiddenPart[] All = { HiddenPart.LeftLeg, HiddenPart.RightLeg, HiddenPart.Heart, HiddenPart.RightArm, HiddenPart.LeftArm };

        /// <summary>Trùm chặng 1 giấu Chân trái, chặng 2 giấu Chân phải, chặng 3 giấu Trái tim, trận khó giấu Tay phải.</summary>
        public static HiddenPart? HiddenIn(Encounter encounter)
        {
            switch (encounter.BossStage)
            {
                case 1: return HiddenPart.LeftLeg;
                case 2: return HiddenPart.RightLeg;
                case 3: return HiddenPart.Heart;
                default: return encounter.IsHard ? HiddenPart.RightArm : (HiddenPart?)null;
            }
        }

        public static string NameOf(HiddenPart part) =>
            part == HiddenPart.LeftLeg ? "Chân trái" : part == HiddenPart.RightLeg ? "Chân phải" : part == HiddenPart.RightArm ? "Tay phải" : part == HiddenPart.LeftArm ? "Tay trái" : "Trái tim";

        public static string PowerOf(HiddenPart part)
        {
            switch (part)
            {
                case HiddenPart.LeftLeg: return "Dò đường: chọn 1 trong 3 điểm đến thay vì 2";
                case HiddenPart.RightLeg: return "Lách đi: mỗi run một lần, đổi đội hình địch của trận thường sắp tới";
                case HiddenPart.RightArm: return "Vá nhanh: mỗi trận vá miễn phí 1 độ bền";
                case HiddenPart.LeftArm: return "Tháo khéo: mỗi trận, một zombie đã chết không bị mòn bộ phận nào";
                default: return "Nhịp đập: chọn một zombie, mỗi trận nó sống lại một lần với nửa máu";
            }
        }

        public static string HintOf(HiddenPart part)
        {
            switch (part)
            {
                case HiddenPart.LeftLeg: return "Trùm chặng 1 còn giấu một phần của bạn. Nó chỉ lộ ra khi trận đấu kết thúc thật nhanh.";
                case HiddenPart.RightLeg: return "Trùm chặng 2 còn giấu một phần của bạn. Hãy để hắn tự cạn máu, đừng hạ bằng đòn đánh.";
                case HiddenPart.LeftArm: return "Vài sự kiện trên đường còn giấu một phần của bạn. Nó đòi đổi bằng một con trong bầy.";
                case HiddenPart.RightArm: return "Trận khó còn giấu một phần của bạn. Nó chỉ lộ ra khi không zombie nào của bạn chết.";
                default: return "Nhà khoa học còn giữ trái tim bạn. Hãy tới gặp ông ta với một bầy ít hơn.";
            }
        }

        public const int FastBossRounds = 5;
        public const int SmallSquad = 4;

        /// <summary>Trận vừa thắng có đủ điều kiện tìm ra mảnh giấu trong đó không.</summary>
        public static HiddenPart? FoundIn(Encounter encounter, BattleReport report)
        {
            if (!report.Won || !(HiddenIn(encounter) is HiddenPart part)) return null;
            bool found;
            switch (part)
            {
                case HiddenPart.LeftLeg: found = report.Rounds <= FastBossRounds; break;
                case HiddenPart.RightLeg: found = !report.Fighters.First(f => f.Enemy == encounter.Boss).KilledByStrike; break;
                case HiddenPart.RightArm: found = !report.Fighters.Any(f => f.Side == Side.Player && !f.Summoned && f.Died); break;
                default: found = report.Fighters.Count(f => f.Side == Side.Player && !f.Summoned) <= SmallSquad; break;
            }
            return found ? part : (HiddenPart?)null;
        }
    }
}
