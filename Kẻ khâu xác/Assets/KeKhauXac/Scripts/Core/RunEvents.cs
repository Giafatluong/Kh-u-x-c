using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>Một lựa chọn trong sự kiện. Cái giá phải ghi rõ trong Price để người chơi biết trước khi bấm.</summary>
    public sealed class EventChoice
    {
        public readonly string Text;
        public readonly string Price;
        /// <summary>Phải chọn một zombie. Hy sinh thì con đó mất hẳn.</summary>
        public bool NeedsZombie;
        public bool Sacrifices;
        /// <summary>Thịt phải trả.</summary>
        public int Meat;
        /// <summary>Việc này được nhớ tới hết run, để sự kiện sau xét trong Appears.</summary>
        public string Remember;
        /// <summary>Làm và trả về câu kể kết quả. Số thứ hai là ô của zombie đã chọn, -1 nếu không cần.</summary>
        internal readonly Func<Run, int, string> Apply;

        internal EventChoice(string text, string price, Func<Run, int, string> apply)
        {
            Text = text;
            Price = price;
            Apply = apply;
        }
    }

    public sealed class EventDef
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Story;
        public readonly EventChoice[] Choices;
        /// <summary>Điều kiện để sự kiện này xuất hiện, null là lúc nào cũng có thể.</summary>
        internal Func<Run, bool> Appears;
        /// <summary>Nối tiếp một lựa chọn trước đó.</summary>
        internal bool FollowsUp;

        internal EventDef(string id, string name, string story, params EventChoice[] choices)
        {
            Id = id;
            Name = name;
            Story = story;
            Choices = choices;
        }

        /// <summary>Tay trái của nhân vật chỉ giấu trong sự kiện có lựa chọn hy sinh.</summary>
        public bool HidesLeftArm => Choices.Any(c => c.Sacrifices);
    }

    /// <summary>Các sự kiện trước trận. GDD chỉ cho một ví dụ (hy sinh một zombie lấy bộ phận cấp 2), phần còn lại do code tự đặt.</summary>
    public static class EventCatalog
    {
        static EventChoice Leave(string text) => new EventChoice(text, "Không mất gì, không được gì", (run, _) => "Bạn quay lưng đi tiếp.");

        static EventChoice Sacrifice(string text, string price, Func<Run, int, string> apply) =>
            new EventChoice(text, price, apply) { NeedsZombie = true, Sacrifices = true };

        public static readonly EventDef Table = new EventDef("table", "Bàn mổ bỏ hoang",
            "Một bàn mổ còn sáng đèn giữa bãi xác. Dao kéo xếp ngay ngắn, chỉ còn mới. Ai đó vừa rời khỏi đây.",
            Sacrifice("Đặt một zombie lên bàn", "Mất hẳn con đó và mọi thứ khâu trên nó. Nhận lại Đầu, Thân hoặc Tay của nó, bản cấp 2", (run, i) => run.RefinePart(i)),
            new EventChoice("Vơ vội đồ trên bàn", "Một nửa khả năng có 1 bộ phận, một nửa khả năng địch trận này thêm 2 máu",
                (run, _) => run.Flip(50) ? run.FindPart(null) : run.AlertEnemies(2)),
            Leave("Tắt đèn rồi đi"));

        public static readonly EventDef Blood = new EventDef("blood", "Vũng máu còn ấm",
            "Máu loang trên nền gạch mà không đông. Bạn cúi xuống, và nó bò về phía tay bạn. Nó nhận ra bạn.",
            Sacrifice("Dìm một zombie xuống vũng máu", "Mất hẳn con đó và mọi thứ khâu trên nó. Nhận 1 lọ gen ngẫu nhiên", (run, i) =>
            {
                run.Bury(i);
                return run.FindGene();
            }),
            new EventChoice("Uống", "Một nửa khả năng thêm 6 Thịt, một nửa khả năng địch trận này thêm 2 máu",
                (run, _) => run.Flip(50) ? run.GainMeat(6) : run.AlertEnemies(2)),
            Leave("Bước qua"));

        public static readonly EventDef Dealer = new EventDef("dealer", "Kẻ buôn xác",
            "Một người đẩy xe kéo phủ bạt. Hắn không hỏi bạn là ai, chỉ hỏi bạn có gì để bán.",
            Sacrifice("Bán một zombie", "Mất hẳn con đó và mọi thứ khâu trên nó. Nhận 8 Thịt", (run, i) =>
            {
                run.Bury(i);
                return run.GainMeat(8);
            }),
            new EventChoice("Mua lọ gen hắn giấu", "Trả 7 Thịt. Nhận 1 lọ gen ngẫu nhiên", (run, _) => run.FindGene()) { Meat = 7 },
            Leave("Lắc đầu"));

        public static readonly EventDef Power = new EventDef("power", "Trạm điện nhà xác",
            "Cầu dao còn điện. Người ta từng thử đánh thức người chết ở đây, trước cả khi có huyết thanh.",
            new EventChoice("Nối dây vào một zombie", "Sáu phần mười: lành mọi bộ phận và một bộ phận lên cấp 2. Bốn phần mười: mọi bộ phận mất 1 độ bền",
                (run, i) => run.Electrify(i)) { NeedsZombie = true },
            new EventChoice("Tháo dây đồng làm chỉ khâu", "Vá miễn phí 2 độ bền trước trận này", (run, _) => run.GainRepairs(2)));

        public static readonly PartDef[] MedicalParts = { PartCatalog.HeadNurse, PartCatalog.HeadDoctor, PartCatalog.TorsoMedic, PartCatalog.ArmSyringe };

        public static readonly EventDef Ambulance = new EventDef("ambulance", "Xe cứu thương lật",
            "Đèn xe vẫn quay. Thùng xe bật mở, đồ y tế văng khắp đường. Có tiếng chân chạy tới từ xa.",
            new EventChoice("Lục hết xe", "Nhận 2 bộ phận y tế. Địch trận này thêm 3 máu", (run, _) =>
                run.FindPart(MedicalParts) + " " + run.FindPart(MedicalParts) + " " + run.AlertEnemies(3)),
            new EventChoice("Chộp một món rồi chạy", "Nhận 1 bộ phận ngẫu nhiên", (run, _) => run.FindPart(null)));

        public static readonly EventDef Survivor = new EventDef("survivor", "Người còn sống",
            "Trong đống xác có một người còn thở. Anh ta nhìn bạn và không hét lên. Anh ta từng làm ở phòng thí nghiệm.",
            new EventChoice("Để bầy ăn", "Thêm 5 Thịt", (run, _) => run.GainMeat(5)),
            new EventChoice("Nghe anh ta kể rồi thả đi", "Thêm 1 lần đổi thẻ khả năng trong run này. Anh ta sẽ nhớ bạn", (run, _) => run.GainReroll()) { Remember = Freed });

        const string Freed = "freed_survivor";

        public static readonly EventDef Friend = new EventDef("friend", "Người quen cũ",
            "Người bạn đã thả đi đứng chờ bên đường, tay ôm một túi vải. Anh ta run, nhưng không bỏ chạy.",
            new EventChoice("Nhận túi đồ nghề", "Vá lành mọi bộ phận của cả bầy", (run, _) => run.MendAll()),
            new EventChoice("Nhờ anh ta đánh lạc hướng", "Mỗi địch trận này mất 2 máu", (run, _) => run.WeakenEnemies(2)))
        { Appears = run => run.Remembers(Freed), FollowsUp = true };

        public static readonly EventDef Specimens = new EventDef("specimens", "Phòng mẫu vật",
            "Từng dãy lọ thủy tinh, mỗi lọ một mảnh người. Nhãn ghi ngày tháng, và chữ ký của ông ta.",
            new EventChoice("Đập tủ lấy một mẫu", "Mở khóa mãi mãi 1 bộ phận ngẫu nhiên và có nó ngay. Địch trận này thêm 3 máu", (run, _) => run.UnlockPart() + " " + run.AlertEnemies(3)),
            new EventChoice("Lấy máu còn trong ống", "Thêm 2 ADN", (run, _) => run.GainDna(2)))
        { Appears = run => run.HasLockedParts };

        public static readonly EventDef Tape = new EventDef("tape", "Cuộn băng ghi hình",
            "Màn hình nhấp nháy. Trên đó là bạn, nằm trên bàn, tim vừa ngừng đập. Giọng ông ta đọc hai chữ: thất bại.",
            new EventChoice("Xem tới hết", "Trả 4 Thịt vì mất thời gian. Thêm 3 ADN", (run, _) => run.GainDna(3)) { Meat = 4 },
            new EventChoice("Đập màn hình", "Thêm 3 Thịt", (run, _) => run.GainMeat(3)));

        public static readonly EventDef Colleague = new EventDef("colleague", "Ca trực đêm",
            "Người trực nhà xác ngẩng lên. Cô ấy từng ngồi cạnh bạn nhiều năm, và cô ấy nhận ra đường chỉ của bạn.",
            new EventChoice("Nhờ cô ấy khâu lại một con", "Con đó lành mọi bộ phận", (run, i) => run.Mend(i)) { NeedsZombie = true },
            new EventChoice("Giật chùm chìa khóa kho xác", "Nhận 2 bộ phận ngẫu nhiên. Cô ấy báo động, địch trận này thêm 3 máu", (run, _) =>
                run.FindPart(null) + " " + run.FindPart(null) + " " + run.AlertEnemies(3)));

        public static readonly EventDef[] All = { Table, Blood, Dealer, Power, Ambulance, Survivor, Friend, Specimens, Tape, Colleague };

        /// <summary>Null nếu không có mã này.</summary>
        public static EventDef Find(string id) => All.FirstOrDefault(e => e.Id == id);
    }

    /// <summary>Phần sự kiện của một run: chọn, trả giá, nhận kết quả rồi sang bàn khâu.</summary>
    public sealed partial class Run
    {
        /// <summary>Sự kiện của trận sắp đánh, null nếu trận này không có.</summary>
        public EventDef Event => Phase == RunPhase.Event ? Encounter.Event : null;
        /// <summary>Câu kể kết quả, rỗng khi chưa chọn.</summary>
        public string EventResult { get; private set; } = "";

        readonly List<string> seenEvents = new List<string>();
        readonly List<string> memories = new List<string>();

        internal bool Remembers(string memory) => memories.Contains(memory);

        /// <summary>Đôi khi một trong các trận thường kèm sự kiện. Ưu tiên sự kiện chưa gặp trong run.</summary>
        void AddEventToPaths()
        {
            if (FightNumber < RunRules.EventsFromFight || !Flip(RunRules.EventChance)) return;
            var pool = EventCatalog.All.Where(e => e.Appears == null || e.Appears(this)).ToList();
            var fresh = pool.Where(e => !seenEvents.Contains(e.Id)).ToList();
            if (fresh.Count == 0) fresh = pool;
            // Sự kiện nối tiếp việc đã làm thì tới trước, nếu không người chơi hiếm khi thấy.
            if (fresh.Any(e => e.FollowsUp)) fresh.RemoveAll(e => !e.FollowsUp);
            int index = paths.FindIndex(p => !p.IsHard);
            if (index >= 0) paths[index] = paths[index].WithEvent(fresh[random.Next(fresh.Count)]);
        }

        public bool CanChoose(EventChoice choice) =>
            Event != null && EventResult == "" && Meat >= choice.Meat && (!choice.NeedsZombie || Enumerable.Range(0, Squad.Length).Any(i => CanChoose(choice, i)));

        /// <summary>Hy sinh thì phải còn ít nhất một con khác để đánh trận sắp tới.</summary>
        public bool CanChoose(EventChoice choice, int zombie) =>
            Event != null && EventResult == "" && choice.NeedsZombie && Meat >= choice.Meat && zombie >= 0 && Squad[zombie].IsComplete &&
            (!choice.Sacrifices || Squad.Count(z => z.IsComplete) > 1);

        public bool Choose(EventChoice choice, int zombie = -1)
        {
            if (Event == null || !Event.Choices.Contains(choice) || !(choice.NeedsZombie ? CanChoose(choice, zombie) : CanChoose(choice))) return false;
            Meat -= choice.Meat;
            LastDna = 0;
            LastUnlock = null;
            if (choice.Remember != null) memories.Add(choice.Remember);
            EventResult = choice.Apply(this, zombie);
            return true;
        }

        /// <summary>Xem kết quả xong thì vào bàn khâu.</summary>
        public void LeaveEvent()
        {
            if (Event != null && EventResult != "") Phase = RunPhase.Sewing;
        }

        // ---------- Các kết quả ----------

        internal bool Flip(int percent) => random.Next(100) < percent;

        internal void Bury(int index)
        {
            if (Squad[index] == heartZombie) heartZombie = null;
            Squad[index] = EmptyZombie();
        }

        internal string RefinePart(int index)
        {
            var parts = new[] { SewSlot.Head, SewSlot.Torso, SewSlot.Arm }.Select(s => Squad[index][s]).ToList();
            // Có phần chưa lên cấp thì ưu tiên phần đó, để lần hy sinh nào cũng được lợi.
            var plain = parts.Where(p => p.Upgraded != null).ToList();
            var picked = plain.Count > 0 ? plain[random.Next(plain.Count)].Upgraded : parts[random.Next(parts.Count)];
            var name = Squad[index].Name;
            Bury(index);
            AddToStash(new Piece(picked));
            return $"{name} không dậy nữa. Trên bàn còn lại {picked.Name}, chắc hơn trước.";
        }

        internal string FindPart(PartDef[] wanted)
        {
            var goods = ShopPool().Where(p => wanted == null || wanted.Contains(p.Base)).ToList();
            var part = goods[random.Next(goods.Count)];
            AddToStash(new Piece(part));
            return $"Bạn nhặt được {part.Name}.";
        }

        internal string FindGene()
        {
            var genes = GenePool();
            var gene = genes[random.Next(genes.Count)];
            AddToStash(new Piece(gene));
            return $"Bạn có một lọ gen {gene.Name}.";
        }

        internal string GainMeat(int amount)
        {
            Meat += amount;
            return $"Bạn có thêm {amount} Thịt.";
        }

        internal string GainDna(int amount)
        {
            EarnDna(amount);
            return $"Bạn có thêm {amount} ADN.";
        }

        internal string UnlockPart()
        {
            LastUnlock = PartCatalog.Find(setup.Locked[random.Next(setup.Locked.Count)]);
            setup.Locked.Remove(LastUnlock.Id);
            AddToStash(new Piece(LastUnlock));
            return $"Kính vỡ. Trong tay bạn là {LastUnlock.Name}.";
        }

        internal string MendAll()
        {
            for (int i = 0; i < Squad.Length; i++) Mend(i);
            return "Chỉ mới, kim mới. Cả bầy lành lặn.";
        }

        internal string Mend(int index)
        {
            foreach (var slot in ZombieBuild.AllSlots) Squad[index].Repair(slot, 9);
            return $"{Squad[index].Name} được khâu lại, chắc như mới.";
        }

        internal string WeakenEnemies(int hp)
        {
            Encounter = Encounter.WithBonusHp(-hp);
            return $"Địch đuổi theo anh ta mệt lả: mỗi con mất {hp} máu.";
        }

        internal string GainRepairs(int amount)
        {
            FreeRepairs += amount;
            return $"Bạn được vá miễn phí {amount} độ bền trước trận này.";
        }

        internal string GainReroll()
        {
            AbilityRerollsLeft++;
            return "Anh ta kể những gì họ đã làm với bạn. Bạn được đổi thẻ khả năng thêm 1 lần.";
        }

        internal string AlertEnemies(int hp)
        {
            Encounter = Encounter.WithBonusHp(hp);
            return $"Địch nghe thấy tiếng động và chuẩn bị sẵn: mỗi con có thêm {hp} máu.";
        }

        internal string Electrify(int index)
        {
            var zombie = Squad[index];
            if (!Flip(60))
            {
                foreach (var slot in ZombieBuild.AllSlots) zombie.Wear(slot, 1);
                return $"Khét lẹt. Mọi bộ phận của {zombie.Name} mất 1 độ bền.";
            }
            Mend(index);
            var plain = ZombieBuild.AllSlots.Where(s => zombie[s]?.Upgraded != null).ToList();
            if (plain.Count == 0) return $"{zombie.Name} giật nảy rồi đứng dậy, lành lặn.";
            var picked = plain[random.Next(plain.Count)];
            var better = zombie[picked].Upgraded;
            zombie.Restore(picked, new Piece(better));
            return $"{zombie.Name} giật nảy rồi đứng dậy, lành lặn. Nó có {better.Name}.";
        }
    }
}