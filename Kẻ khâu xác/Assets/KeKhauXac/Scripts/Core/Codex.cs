using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>Phần tiến trình của cuốn sổ: những bộ phận người chơi từng có trong tay. Mở khóa hay chưa thì xem Unlocks.</summary>
    public sealed partial class Profile
    {
        /// <summary>Mã của các bộ phận cấp 1 đã từng có.</summary>
        public List<string> SeenParts = new List<string>();

        public bool HasSeen(PartDef part) => SeenParts.Contains(part.Base.Id);

        /// <summary>Ghi vào sổ các bộ phận đang có. Trả về true nếu có món mới, tức là cần lưu lại.</summary>
        public bool Discover(IEnumerable<PartDef> parts)
        {
            int before = SeenParts.Count;
            foreach (var part in parts)
                if (part != null && !HasSeen(part)) SeenParts.Add(part.Base.Id);
            return SeenParts.Count > before;
        }
    }

    /// <summary>Cuốn sổ: bộ phận xếp theo loại, và chỗ kiếm từng món.</summary>
    public static class Codex
    {
        /// <summary>Thứ tự các trang.</summary>
        public static readonly PartKind[] Kinds = { PartKind.Head, PartKind.Torso, PartKind.Arm, PartKind.Leg, PartKind.Brain, PartKind.Gene };

        /// <summary>Mọi địch có rơi bộ phận. Thêm địch mới có đồ rơi thì thêm vào đây, bài kiểm tra sẽ nhắc nếu quên.</summary>
        public static readonly EnemyDef[] Droppers =
        {
            EnemyCatalog.Civilian, EnemyCatalog.Police, EnemyCatalog.Hunter, EnemyCatalog.Nurse,
            EnemyCatalog.Flamer, EnemyCatalog.Soldier, EnemyCatalog.Shield, EnemyCatalog.Butcher,
            EnemyCatalog.Sniper, EnemyCatalog.Cleaner, EnemyCatalog.Officer, EnemyCatalog.Sawyer
        };

        public static List<PartDef> PartsOf(PartKind kind) => PartCatalog.All.Where(p => p.Kind == kind).ToList();

        /// <summary>Kiếm bộ phận này ở đâu, viết thành câu cho người chơi.</summary>
        public static string SourceOf(PartDef part)
        {
            part = part.Base;
            if (part.Kind == PartKind.Gene) return "Có trong lọ gen sau trận khó và trận trùm";
            var ways = new List<string>();
            var enemies = Droppers.Where(e => e.Drops.Contains(part)).Select(e => e.Name).ToList();
            if (enemies.Count > 0) ways.Add("rơi ra từ " + string.Join(", ", enemies));
            if (!part.NotSold) ways.Add("bán ở cửa hàng" + ShopNote(part.Kind));
            return TextUtil.Capitalize(string.Join(", hoặc ", ways));
        }

        static string ShopNote(PartKind kind) =>
            kind == PartKind.Leg ? $" từ trận {RunRules.LegsFromFight}" : kind == PartKind.Brain ? $" từ trận {RunRules.BrainsFromFight}" : "";
    }
}