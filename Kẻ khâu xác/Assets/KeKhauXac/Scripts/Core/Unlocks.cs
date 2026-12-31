using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>ADN và mở khóa bộ phận. Muốn đổi bộ có sẵn, giá hay tiền thưởng thì sửa ở đây.</summary>
    public static class Unlocks
    {
        public const int DnaPerWin = 1;
        public const int DnaPerBoss = 3;
        public const int GenePrice = 6;

        /// <summary>Những món phải mở khóa. Món không có ở đây thì có sẵn từ run đầu.</summary>
        public static readonly PartDef[] Locked =
        {
            PartCatalog.HeadHooded, PartCatalog.HeadWolf, PartCatalog.HeadDoctor,
            PartCatalog.TorsoBeast, PartCatalog.TorsoSoldier, PartCatalog.TorsoRotting,
            PartCatalog.ArmRot, PartCatalog.ArmHook, PartCatalog.ArmDigger,
            PartCatalog.LegCentipede, PartCatalog.LegSpring,
            PartCatalog.BrainHunter, PartCatalog.BrainSoldier, PartCatalog.BrainAvenger,
            PartCatalog.GeneSplit, PartCatalog.GeneParasite, PartCatalog.GeneHybrid, PartCatalog.GeneUnstable,
            PartCatalog.GeneTwoBrains, PartCatalog.GeneTwoTorsos
        };

        public static int PriceOf(PartDef part) => part.Kind == PartKind.Gene ? GenePrice : 4;

        public static int DnaOf(Encounter encounter) => encounter.IsBoss ? DnaPerBoss : DnaPerWin;
    }

    /// <summary>Phần tiến trình của ADN.</summary>
    public sealed partial class Profile
    {
        public int Dna;
        /// <summary>Mã các bộ phận đã mở khóa, không kể những món có sẵn.</summary>
        public List<string> UnlockedParts = new List<string>();
        /// <summary>False là tiến trình lưu từ trước khi có ADN.</summary>
        public bool HasDna;

        public bool IsOpen(PartDef part) => !Unlocks.Locked.Contains(part.Base) || UnlockedParts.Contains(part.Base.Id);

        /// <summary>Gọi sau khi mở file. Tiến trình từ trước khi có ADN thì giữ mọi món người chơi từng có.</summary>
        public Profile Prepare()
        {
            // Món đã bỏ khỏi game mà lỡ mở khóa rồi thì trả lại ADN. Chỉ có gen từng bị bỏ.
            Dna += UnlockedParts.RemoveAll(PartCatalog.IsRemoved) * Unlocks.GenePrice;
            if (HasDna) return this;
            HasDna = true;
            foreach (var part in Unlocks.Locked.Where(HasSeen)) Open(part);
            return this;
        }

        public bool CanUnlock(PartDef part) => !IsOpen(part) && Dna >= Unlocks.PriceOf(part.Base);

        /// <summary>Mở bằng ADN. Món mới xuất hiện từ run sau.</summary>
        public bool Unlock(PartDef part)
        {
            if (!CanUnlock(part)) return false;
            Dna -= Unlocks.PriceOf(part.Base);
            Open(part);
            return true;
        }

        void Open(PartDef part)
        {
            if (!IsOpen(part)) UnlockedParts.Add(part.Base.Id);
        }
    }

    /// <summary>Phần ADN và bộ phận bị khóa của một run.</summary>
    public sealed partial class Run
    {
        /// <summary>ADN kiếm được từ đầu run.</summary>
        public int Dna { get; private set; }
        /// <summary>ADN vừa kiếm được ở trận hay sự kiện gần nhất.</summary>
        public int LastDna { get; private set; }
        /// <summary>Bộ phận vừa được mở khóa hẳn nhờ sự kiện, null nếu không có.</summary>
        public PartDef LastUnlock { get; private set; }

        /// <summary>Đang đánh lại trận cuối để xem kết kia, không được ADN lần nữa.</summary>
        bool replaying;

        public bool HasLockedParts => setup.Locked.Count > 0;

        bool IsAvailable(PartDef part) => !setup.Locked.Contains(part.Id);

        /// <summary>Những món trận này có thể rơi ra, bỏ các món chưa mở khóa.</summary>
        public List<PartDef> DropsOf(Encounter encounter) => encounter.Drops.Where(IsAvailable).ToList();

        void EarnDna(int amount)
        {
            LastDna = amount;
            Dna += amount;
        }
    }
}