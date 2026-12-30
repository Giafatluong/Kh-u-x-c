using System;
using System.Collections.Generic;
using System.Linq;

namespace KeKhauXac.Core
{
    /// <summary>
    /// Tiến trình giữ lại giữa các run. Chỉ dùng trường công khai kiểu đơn giản để giao diện lưu được thành JSON.
    /// Đổi tên trường hoặc tên trong enum HiddenPart, Ending là mất dữ liệu cũ của người chơi.
    /// </summary>
    [Serializable]
    public sealed partial class Profile
    {
        public int RunsFinished;
        public int Wins;
        public List<string> Bodies = new List<string>();
        public List<string> WonBodies = new List<string>();
        public List<string> Parts = new List<string>();
        public List<string> LastBosses = new List<string>();
        public List<string> Endings = new List<string>();
        /// <summary>Run đang chơi dở, nằm chung file với tiến trình để hai thứ không lệch nhau.</summary>
        public RunSave SavedRun = new RunSave();
        public bool Muted;

        public bool IsUnlocked(BodyDef body) => body == BodyCatalog.GraveDigger || Bodies.Contains(body.Id);
        public bool Has(HiddenPart part) => Parts.Contains(part.ToString());
        public bool HasSeen(Ending ending) => Endings.Contains(ending.ToString());

        /// <summary>Đầu run bày 2 cơ thể ngẫu nhiên trong số đã mở.</summary>
        public List<BodyDef> OfferBodies(Random random) =>
            BodyCatalog.All.Where(IsUnlocked).OrderBy(_ => random.Next()).Take(2).ToList();

        public RunSetup SetupFor(BodyDef body) => new RunSetup
        {
            Body = body,
            Powers = HiddenParts.All.Where(Has).ToList(),
            // Run đầu tiên cố định để người mới gặp đúng những kẻ có trong phần mở đầu.
            FixedBosses = RunsFinished == 0,
            AvoidBosses = LastBosses.ToList(),
            FinalUnlocked = Wins > 0,
            Locked = Unlocks.Locked.Where(p => !IsOpen(p)).Select(p => p.Id).ToList()
        };

        /// <summary>Ghi lại kết quả ngay sau mỗi trận, trả về những điều mới để báo cho người chơi.</summary>
        public List<string> Record(Run run, Encounter encounter, BattleReport report)
        {
            var news = new List<string>();
            Dna += run.LastDna;
            if (run.LastDna > 0) news.Add($"Được {run.LastDna} ADN.");
            if (HiddenParts.FoundIn(encounter, report) is HiddenPart part) Find(part, news);

            if (report.Won && encounter.BossStage == 1) Unlock(BodyCatalog.Firefighter, news);
            if (report.Won && encounter.BossStage == 2) Unlock(BodyCatalog.MadDoctor, news);
            bool beatScientist = report.Won && encounter.BossStage == RunRules.StageCount;
            if (beatScientist)
            {
                Wins++;
                if (!WonBodies.Contains(run.Body.Id)) WonBodies.Add(run.Body.Id);
                Unlock(BodyCatalog.BeastKeeper, news);
                if (WonBodies.Count >= 2) Unlock(BodyCatalog.Boxer, news);
                if (Wins == 1) news.Add("Nhà khoa học trốn thoát. Từ run sau, hạ ông ta lần nữa thì mở trận cuối.");
            }

            // Trận cuối không tính lại: hạ Nhà khoa học ở trận 12 đã là thắng run.
            if (beatScientist || run.Phase == RunPhase.Lost)
            {
                RunsFinished++;
                LastBosses = run.Bosses.Take(2).Select(b => b.Name).ToList();
            }
            return news;
        }

        /// <summary>Ghi lại lựa chọn vừa làm trong sự kiện: hy sinh một zombie thì tìm được Tay trái.</summary>
        public List<string> Record(Run run, EventChoice choice)
        {
            var news = new List<string>();
            Dna += run.LastDna;
            if (run.LastUnlock != null)
            {
                Open(run.LastUnlock);
                news.Add($"Đã mở khóa {run.LastUnlock.Name} cho mọi run sau.");
            }
            if (choice.Sacrifices) Find(HiddenPart.LeftArm, news);
            return news;
        }

        void Find(HiddenPart part, List<string> news)
        {
            if (Has(part)) return;
            Parts.Add(part.ToString());
            news.Add($"Tìm được {HiddenParts.NameOf(part)} của bạn. Từ run sau có {HiddenParts.PowerOf(part)}.");
            Unlock(BodyCatalog.NightNurse, news);
        }

        public void See(Ending ending)
        {
            if (!HasSeen(ending)) Endings.Add(ending.ToString());
        }

        void Unlock(BodyDef body, List<string> news)
        {
            if (IsUnlocked(body)) return;
            Bodies.Add(body.Id);
            news.Add($"Mở cơ thể khởi đầu mới: {body.Name}.");
        }
    }
}
