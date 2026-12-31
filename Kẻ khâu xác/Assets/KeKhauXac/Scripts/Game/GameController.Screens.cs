using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>Các màn hình ngoài bàn khâu và trận đấu: bãi xác, chọn đường, hai kết thúc, hết run.</summary>
    public sealed partial class GameController
    {
        // ---------- Bãi xác: chọn cơ thể khởi đầu ----------

        void ShowStart()
        {
            const float width = 520, height = 330, gap = 60;
            StopAllCoroutines();
            Ui.Clear(root);
            Ui.Button(root, "Về menu", 20, 20, 200, 56, ShowMenu, Ui.EmptySlot);
            Ui.Label(root, "KẺ KHÂU XÁC", 0, 50, ScreenWidth, 100, 72, Ui.Light, style: FontStyle.Bold);
            Ui.Label(root, "Họ ghi hai chữ “thất bại” rồi vứt bạn ra bãi xác. Bạn tỉnh dậy. Chọn một cơ thể để khâu mình vào.",
                0, 155, ScreenWidth, 40, 24, Ui.Muted);
            if (HasSavedRun) Ui.Label(root, "Bạn còn một run đang dở. Bắt đầu run mới thì mất run đó.", 0, 198, ScreenWidth, 30, 20, Ui.Warning);

            var bodies = profile.OfferBodies(new System.Random());
            float x = (ScreenWidth - bodies.Count * width - (bodies.Count - 1) * gap) / 2;
            foreach (var body in bodies)
            {
                var card = Ui.Panel("Body " + body.Name, root, x, 240, width, height, Ui.Paper).Page();
                Ui.Label(card.transform, body.Name, 10, 24, width - 20, 60, 40, Ui.Ink, style: FontStyle.Bold);
                Ui.Label(card.transform, body.StartPart == null ? "Không mang gì theo" : $"Mang sẵn 1 {body.StartPart.Name}", 20, 100, width - 40, 40, 24, Ui.Thread);
                Ui.Label(card.transform, body.Rule, 30, 150, width - 60, 100, 22, Ui.Ink);
                Ui.Label(card.transform, "Bấm để bắt đầu", 20, 270, width - 40, 36, 18, Ui.Ink);
                Feel.Sheet(card);
                card.gameObject.AddComponent<DragSource>().Clicked = () => StartRun(body);
                x += width + gap;
            }

            var found = HiddenParts.All.Select(p => profile.Has(p) ? $"{HiddenParts.NameOf(p)}. {HiddenParts.PowerOf(p)}" : $"{HiddenParts.NameOf(p)}: chưa tìm thấy");
            DrawList("Phần cơ thể của bạn", found, 260);
            var others = BodyCatalog.All.Where(b => b != BodyCatalog.GraveDigger)
                .Select(b => profile.IsUnlocked(b) ? $"{b.Name}: đã mở" : $"{b.Name}: {b.Unlock.ToLowerInvariant()}");
            DrawList("Cơ thể khởi đầu", others, 980);

            var stats = $"Đã đi {profile.RunsFinished} run, thắng {profile.Wins}";
            if (profile.HasSeen(Ending.Overlord)) stats += ", đã thấy kết thúc Bá chủ";
            if (profile.HasSeen(Ending.Sacrifice)) stats += ", đã thấy kết thúc Hi sinh";
            Ui.Label(root, stats, 0, 1000, ScreenWidth, 34, 20, Ui.Muted);
        }

        void DrawList(string title, IEnumerable<string> lines, float x)
        {
            Ui.Label(root, title, x, 650, 680, 40, 26, Ui.Paper, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(root, string.Join("\n", lines), x, 700, 680, 250, 20, Ui.Muted, TextAnchor.UpperLeft);
        }

        // ---------- Chọn đường ----------

        void ShowPath()
        {
            const float width = 560, height = 690, gap = 40;
            Ui.Clear(root);
            DrawCorner(20);
            Ui.Label(root, $"Trận {run.FightNumber}/{RunRules.FightCount}: chọn điểm đến", 0, 20, ScreenWidth, 60, 40, Ui.Light, style: FontStyle.Bold);
            Ui.Label(root, $"Bầy của bạn: {string.Join(", ", squad.Where(z => z.IsComplete).Select(z => z.Name))}     Thua {run.Losses}/{run.MaxLosses}",
                0, 84, ScreenWidth, 34, 20, Ui.Muted);

            float x = (ScreenWidth - run.Paths.Count * width - (run.Paths.Count - 1) * gap) / 2;
            for (int i = 0; i < run.Paths.Count; i++)
            {
                int index = i;
                var path = run.Paths[i];
                var card = Ui.Panel("Path " + i, root, x, 140, width, height, Ui.PanelColor);
                Ui.Label(card.transform, path.Name, 10, 12, width - 20, 44, 32, Ui.Light, style: FontStyle.Bold);
                Ui.Label(card.transform, path.IsHard ? "Trận khó: nhặt nhiều hơn và có lọ gen" : path.Event != null ? $"Trận thường, trước đó có sự kiện: {path.Event.Name}" : "Trận thường",
                    10, 58, width - 20, 30, 20, path.IsHard ? Ui.Warning : path.Event != null ? Ui.Good : Ui.Muted);
                Ui.Label(card.transform, "Hàng trước", 15, 96, 260, 24, 16, Ui.Muted);
                Ui.Label(card.transform, "Hàng sau", 285, 96, 260, 24, 16, Ui.Muted);
                for (int slot = 0; slot < path.Slots.Length; slot++) DrawPathEnemy(card.transform, path, slot);

                var drops = "Có thể rơi: " + string.Join(", ", run.DropsOf(path).Select(p => p.Name));
                if (path.Event != null && path.Event.HidesLeftArm && !profile.Has(HiddenPart.LeftArm)) drops += ". Có sợi chỉ đỏ đứt vương ở đây";
                if (path.HasMutant) drops += ". Có địch đột biến, thắng thì nhặt thêm 1 món";
                Ui.Label(card.transform, drops, 20, 490, width - 40, 100, 18, Ui.Light);
                Ui.Button(card.transform, "Tới đây", width / 2 - 130, 606, 260, 64, () => { run.ChoosePath(index); eventNews = ""; ShowNext(); }, size: 28)
                    .name = "Go " + i;
                x += width + gap;
            }

            var boss = run.StageBoss;
            Ui.Label(root, $"Trùm cuối chặng này: {boss.Name}", 0, 860, ScreenWidth, 44, 30, Ui.Warning, style: FontStyle.Bold);
            Ui.Label(root, $"{boss.Story}.\n{boss.Hp} máu. {boss.CardText(RunRules.BonusDamageAt(run.FightNumber))}. {boss.Note}.", 0, 908, ScreenWidth, 70, 21, Ui.Light);
        }

        void DrawPathEnemy(Transform card, Encounter path, int slot)
        {
            var enemy = path.Slots[slot];
            float x = slot < Battle.RowSize ? 15 : 285, y = 124 + slot % Battle.RowSize * 118;
            var tile = Ui.Panel("Enemy", card, x, y, 260, 108, enemy == null ? Ui.EmptySlot : Ui.EnemyPaper);
            tile.raycastTarget = false;
            if (enemy == null) return;
            tile.Page(enemy);
            float textX = 14;
            var figure = Figure.Of(enemy, FaceOf(path, slot));
            if (!figure.IsEmpty)
            {
                // Chỉ thấy đầu và vai, để vẫn giữ được cỡ hình.
                textX = 92;
                var window = Ui.Rect("Portrait", tile.transform, 8, 6, 84, 94);
                window.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                if (figure.IsWhole) figure.Draw(window, 42, 88, 1);
                else figure.DrawFromTop(window, 42, 2);
            }
            Ui.Label(tile.transform, $"{enemy.Name}, {path.MaxHpOf(enemy)} máu", textX, 8, 244 - textX, 28, 17, Ui.Ink, style: FontStyle.Bold).Shrink(11);
            Ui.Label(tile.transform, enemy.CardText(path.BonusDamage), textX, 36, 250 - textX, 62, 16, Ui.Ink).Shrink(12);
        }

        // ---------- Hai kết thúc ----------

        void ShowEndingChoice()
        {
            Ui.Clear(root);
            DrawCorner(20);
            Ui.Label(root, "Bàn khâu mở ra lần chót", 0, 60, ScreenWidth, 70, 48, Ui.Light, style: FontStyle.Bold);
            Ui.Label(root, "Nhà khoa học đã gục. Dịch bệnh giờ nghe lệnh máu của bạn.", 0, 135, ScreenWidth, 40, 24, Ui.Muted);

            var left = squad.Where(z => z.IsComplete).ToList();
            var sewOn = Ui.Button(root, "Khâu tiếp: khâu Nhà khoa học vào bầy", ScreenWidth / 2 - 320, 210, 640, 80, () => FinishRun(Ending.Overlord), size: 28);
            sewOn.name = "Button Khâu tiếp";
            var hint = Ui.Label(root, "Hoặc tháo chỉ: bấm vào từng con để máu của nó chảy về bạn.", 0, 330, ScreenWidth, 40, 24, Ui.Paper);

            float x = (ScreenWidth - left.Count * ColumnWidth) / 2;
            int remaining = left.Count;
            foreach (var build in left)
            {
                var card = CardView.Create(root, x, 400, build, run.Abilities, System.Array.IndexOf(squad, build));
                x += ColumnWidth;
                bool opened = false;
                Feel.Card(card);
                card.gameObject.AddComponent<DragSource>().Clicked = () =>
                {
                    if (opened) return;
                    opened = true;
                    clock.Paused = false;
                    Sounds.Play(Sound.Rip);
                    StartCoroutine(card.Tear(clock));
                    remaining--;
                    sewOn.gameObject.SetActive(false);
                    hint.text = $"Còn {remaining} con. Tháo hết thì không quay lại được.";
                    if (remaining == 0) FinishRun(Ending.Sacrifice);
                };
            }
        }

        void FinishRun(Ending ending)
        {
            StopAllCoroutines();
            run.ChooseEnding(ending);
            profile.See(ending);
            StoreRun();
            ProfileStore.Save(profile);
            ShowRunEnd();
        }

        static string EndingText(Ending ending) => ending == Ending.Overlord
            ? "Bạn khâu Nhà khoa học vào bầy, rồi để máu mình lan khắp thế giới.\nMọi sinh vật thành một ý thức, là bạn.\n" +
              "Bạn đã hoàn thành giấc mơ của kẻ giết mình, và không còn ai để trò chuyện."
            : "Con cuối cùng nằm xuống. Bạn gọi hết máu và mầm bệnh về mình, rồi tự thiêu.\nDịch chấm dứt, nhà xác lại nhận những cái xác nguyên vẹn.\n" +
              "Không ai biết người đã cứu họ là ai.";

        // ---------- Hết run ----------

        void ShowRunEnd()
        {
            bool won = run.Phase == RunPhase.Won;
            Ui.Clear(root);
            string title = run.Ending == Ending.Overlord ? "BÁ CHỦ" : run.Ending == Ending.Sacrifice ? "HI SINH" : won ? "THẮNG RUN" : "HẾT RUN";
            string text =
                run.Ending is Ending ending ? EndingText(ending)
                : run.LostFinal ? "Bầy của Nhà khoa học đứng vững lần này, nhưng run vẫn tính là thắng. Run sau bạn được thử lại."
                : won ? $"Bạn đã hạ Nhà khoa học, thua {run.Losses} trận trên đường đi. Ông ta trốn thoát."
                : $"Bạn gục ở trận {run.FightNumber}/{RunRules.FightCount}: {lastEncounter.Name}. Máu còn ở bãi xác sẽ lại dựng bạn dậy.";
            Ui.Label(root, title, 0, 80, ScreenWidth, 100, 72, won ? Ui.Good : Ui.Thread, style: FontStyle.Bold);
            Ui.Label(root, text, 0, 190, ScreenWidth, 130, 26, Ui.Light);
            Ui.Label(root, "Bầy cuối cùng của bạn", 0, 340, ScreenWidth, 30, 20, Ui.Muted);

            var survivors = squad.Where(z => z.IsComplete).ToList();
            float x = (ScreenWidth - survivors.Count * ColumnWidth) / 2;
            foreach (var build in survivors)
            {
                CardView.Create(root, x, 380, build, run.Abilities, System.Array.IndexOf(squad, build), 0.8f);
                x += ColumnWidth;
            }

            Ui.Label(root, $"Run này được {run.Dna} ADN, bạn đang có {profile.Dna} ADN", 0, 612, ScreenWidth, 40, 26, Ui.Good, style: FontStyle.Bold);
            if (run.CanReplayFinal)
                Ui.Button(root, "Đánh lại trận cuối", ScreenWidth / 2 - 380, 680, 360, 76, () => { run.ReplayFinal(); ShowNext(); }, Ui.EmptySlot, 28);
            Ui.Button(root, "Run mới", run.CanReplayFinal ? ScreenWidth / 2 + 20 : ScreenWidth / 2 - 180, 680, 360, 76, ShowStart, size: 32);
            Ui.Button(root, "Về menu", ScreenWidth / 2 - 180, 776, 360, 60, ShowMenu, Ui.EmptySlot);
            if (Unlocks.Locked.Any(p => !profile.IsOpen(p)))
                Ui.Button(root, "Mở khóa bộ phận", ScreenWidth / 2 - 180, 852, 360, 60, () => ShowCodex(HiddenPage + 1, 0), Ui.EmptySlot);
        }
    }
}
