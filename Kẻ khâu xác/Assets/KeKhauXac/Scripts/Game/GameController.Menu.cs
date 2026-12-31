using System;
using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>Menu chính và cuốn sổ ghi các mảnh ẩn, bộ phận đã mở khóa.</summary>
    public sealed partial class GameController
    {
        /// <summary>Năm phần cơ thể thật của bạn, vị trí tính trên hình ở menu chính. Người trong hình quay mặt ra ngoài nên tay phải nằm bên trái.</summary>
        static readonly (string Id, string Name, Rect Area)[] OwnBody =
        {
            ("RightArm", "Tay phải", new Rect(40, 300, 180, 200)),
            ("LeftArm", "Tay trái", new Rect(480, 300, 180, 200)),
            ("Heart", "Trái tim", new Rect(275, 420, 150, 100)),
            ("RightLeg", "Chân phải", new Rect(190, 570, 150, 220)),
            ("LeftLeg", "Chân trái", new Rect(360, 570, 150, 220))
        };

        /// <summary>Một món trong sổ, đã mở hay chưa.</summary>
        sealed class CodexEntry
        {
            public string Name;
            /// <summary>Tên hiện ra khi chưa mở. Mảnh ẩn thì vẫn cho biết là phần nào của cơ thể.</summary>
            public string LockedName = "Chưa mở";
            public bool Open;
            public Color Color;
            public Sprite Picture;
            public string Text;
            public string Source;
            /// <summary>Bộ phận mở được bằng ADN, null nếu là mảnh ẩn hoặc đã mở.</summary>
            public PartDef ForSale;
            /// <summary>Có thì cho xem tên và tác dụng dù chưa mở, để biết mình mua gì.</summary>
            public bool Readable => Open || ForSale != null;
        }

        /// <summary>Trang đầu là mảnh ẩn, các trang sau theo Codex.Kinds.</summary>
        const int HiddenPage = 0;

        // ---------- Menu chính ----------

        void ShowMenu()
        {
            StopAllCoroutines();
            Ui.Clear(root);
            Ui.Label(root, "KẺ KHÂU XÁC", 140, 130, 900, 110, 96, Ui.Light, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Stitches(root, 144, 256, 640, false);
            Ui.Label(root, "Họ ghi hai chữ “thất bại”. Bạn tự khâu mình lại.", 140, 274, 900, 40, 24, Ui.Muted, TextAnchor.MiddleLeft);

            float y = 380;
            if (HasSavedRun) MenuButton("Continue", "Chơi tiếp", ref y, ContinueRun, true);
            MenuButton("Play", "Run mới", ref y, ShowStart, !HasSavedRun);
            var all = Enumerable.Range(0, Codex.Kinds.Length + 1).SelectMany(EntriesOf).ToList();
            MenuButton("Codex", $"Sổ khâu xác  {CountOpen(all)}", ref y, () => ShowCodex(HiddenPage, 0), false);
            MenuButton("Quit", "Thoát", ref y, Quit, false);

            DrawOwnBody();
            Ui.Label(root, $"Đã đi {profile.RunsFinished} run, thắng {profile.Wins}", 140, 1000, 1200, 34, 20, Ui.Muted, TextAnchor.MiddleLeft);
        }

        void MenuButton(string name, string text, ref float y, Action onClick, bool main)
        {
            Ui.Button(root, text, 140, y, 420, 76, onClick, main ? Ui.ButtonColor : Ui.EmptySlot, 30).name = "Menu " + name;
            y += 92;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Cơ thể thật của bạn: mảnh đã tìm được thì khâu vào, chưa thì để trống. Bấm vào mảnh để mở sổ.</summary>
        void DrawOwnBody()
        {
            var card = Ui.Panel("OwnBody", root, 1080, 110, 700, 840, Ui.Paper).Page().transform;
            Ui.Label(card, "Cơ thể của bạn", 0, 22, 700, 50, 32, Ui.Ink, style: FontStyle.Bold);
            DrawBodyScrap(card, PartCatalog.HeadNormal, new Rect(265, 86, 170, 180));
            DrawBodyScrap(card, PartCatalog.TorsoNormal, new Rect(235, 280, 230, 270));
            Ui.Stitches(card, 300, 273, 100, false);

            for (int i = 0; i < OwnBody.Length; i++)
            {
                int index = i;
                var (id, name, r) = OwnBody[i];
                bool found = IsFound(id);
                var piece = Ui.Panel("Own " + id, card, r.x, r.y, r.width, r.height, found ? Ui.Thread : Ui.EmptySlot).Scrap();
                Ui.Label(piece.transform, found ? name : name + "\n?", 6, 0, r.width - 12, r.height, 24, Ui.Light, style: FontStyle.Bold);
                Feel.Tile(piece);
                piece.gameObject.AddComponent<DragSource>().Clicked = () => ShowCodex(HiddenPage, index);
                if (!found || id == "Heart") continue;
                bool leg = id.EndsWith("Leg");
                if (leg) Ui.Stitches(card, r.x + 25, 560, 100, false);
                else Ui.Stitches(card, id == "RightArm" ? 227 : 473, r.y + 50, 100, true);
            }
        }

        static void DrawBodyScrap(Transform card, PartDef part, Rect r)
        {
            var scrap = Ui.Panel("Scrap", card, r.x, r.y, r.width, r.height, Ui.EnemyPaper).Scrap();
            scrap.raycastTarget = false;
            if (Art.Of(part) != null) Art.Picture(scrap.transform, Art.Of(part), 10, 10, r.width - 20, r.height - 20);
        }

        bool IsFound(string id) => Enum.TryParse<HiddenPart>(id, out var part) && profile.Has(part);

        // ---------- Sổ ----------

        /// <summary>Ghi các bộ phận đang có vào sổ, có món mới thì mới lưu file.</summary>
        void RecordParts()
        {
            var sewn = squad.SelectMany(z => ZombieBuild.AllSlots.Select(s => z[s]));
            if (profile.Discover(run.Stash.Select(p => p.Part).Concat(sewn))) ProfileStore.Save(profile);
        }

        static string CountOpen(List<CodexEntry> entries) => $"{entries.Count(e => e.Open)}/{entries.Count}";

        static string PageName(int page) => page == HiddenPage ? "Mảnh ẩn" : TextUtil.NameOf(Codex.Kinds[page - 1]);

        List<CodexEntry> EntriesOf(int page) => page == HiddenPage
            ? OwnBody.Select(b => HiddenEntry(b.Id, b.Name)).ToList()
            : Codex.PartsOf(Codex.Kinds[page - 1]).Select(PartEntry).ToList();

        CodexEntry HiddenEntry(string id, string name)
        {
            // Mảnh chưa có trong luật chơi thì nói thẳng, để người chơi khỏi đi tìm.
            bool exists = Enum.TryParse<HiddenPart>(id, out var part);
            return new CodexEntry
            {
                Name = name,
                LockedName = name + ": chưa tìm thấy",
                Open = exists && profile.Has(part),
                Color = Ui.Thread,
                Text = exists ? HiddenParts.PowerOf(part) + "." : "",
                Source = part == HiddenPart.LeftArm ? HiddenParts.HintOf(part) : exists ? "Trận nào ở bàn khâu có dòng chữ về sợi chỉ đỏ đứt là trận đang giấu một phần cơ thể của bạn." : "Chưa tìm được trong bản này."
            };
        }

        CodexEntry PartEntry(PartDef part)
        {
            var lines = new List<string> { part.Description + "." };
            if (ComboCatalog.Of(part) is ComboDef combo)
                lines.Add($"Combo {combo.Name}: đủ {string.Join(", ", combo.Parts.Select(p => p.Name))} trên cùng một zombie. {combo.Description}.");
            if (part.Durability > 0) lines.Add($"Độ bền {part.Durability}.");
            if (part.Upgraded != null) lines.Add($"Cấp 2: {part.Upgraded.Description}.");
            return new CodexEntry
            {
                Name = part.Name,
                LockedName = part.Name,
                Open = profile.IsOpen(part),
                ForSale = profile.IsOpen(part) ? null : part,
                Color = Ui.ColorOf(part.Kind),
                Picture = Art.Of(part),
                Text = string.Join("\n\n", lines),
                Source = Codex.SourceOf(part) + "." + (profile.HasSeen(part) ? "" : " Bạn chưa từng có món này.")
            };
        }

        void ShowCodex(int page, int picked)
        {
            const float width = 198, height = 190, gap = 15;
            const int columns = 5;
            root.gameObject.SetActive(false);
            Ui.Clear(root);
            Ui.Button(root, "Về menu", 20, 20, 200, 56, ShowMenu, Ui.EmptySlot).name = "Button Về menu";
            Ui.Label(root, "Sổ khâu xác", 0, 16, ScreenWidth, 64, 44, Ui.Light, style: FontStyle.Bold);
            Ui.Label(root, $"Bạn có {profile.Dna} ADN", 1380, 14, 520, 40, 30, Ui.Good, style: FontStyle.Bold);
            Ui.Label(root, "Thắng 1 trận được 1 ADN, hạ trùm được 3. Món mới có từ run sau.", 1380, 56, 520, 30, 17, Ui.Muted);

            for (int i = 0; i <= Codex.Kinds.Length; i++)
            {
                int target = i;
                Ui.Button(root, $"{PageName(i)}  {CountOpen(EntriesOf(i))}", 20, 110 + i * 84, 270, 72, () => ShowCodex(target, 0),
                    i == page ? Ui.ButtonColor : Ui.EmptySlot).name = "Page " + i;
            }

            var entries = EntriesOf(page);
            Ui.Panel("Sheet", root, 310, 110, 1050, 900, Ui.PanelColor);
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                float x = 315 + i % columns * (width + 10.5f), y = 118 + i / columns * (height + gap);
                if (i == picked) Ui.Panel("Picked", root, x - 4, y - 4, width + 8, height + 8, Ui.Warning);
                DrawCodexTile(entries[i], i, x, y, width, height).Clicked = () => ShowCodex(page, index);
            }
            DrawCodexDetail(entries[picked], () => ShowCodex(page, picked));
            root.gameObject.SetActive(true);
        }

        DragSource DrawCodexTile(CodexEntry entry, int index, float x, float y, float width, float height)
        {
            var tile = Ui.Panel("Entry " + index, root, x, y, width, height, entry.Open ? entry.Color : Ui.EmptySlot).Scrap();
            if (entry.Open && entry.Picture == null)
                Ui.Label(tile.transform, entry.Name, 10, 0, width - 20, height, 28, InkOn(entry), style: FontStyle.Bold);
            else
            {
                if (entry.Picture != null) DrawCodexPicture(tile.transform, entry, 34, 12, 130, 126);
                else Ui.Label(tile.transform, "?", 0, 12, width, 126, 64, Ui.Muted, style: FontStyle.Bold);
                Ui.Label(tile.transform, entry.Open ? entry.Name : entry.LockedName, 8, 140, width - 16, 44, 19, entry.Open ? Ui.Ink : Ui.Muted, style: FontStyle.Bold).Shrink(12);
            }
            Feel.Tile(tile);
            return tile.gameObject.AddComponent<DragSource>();
        }

        /// <summary>Nền đỏ của mảnh ẩn thì viết chữ sáng, nền giấy màu nhạt thì viết mực đen.</summary>
        static Color InkOn(CodexEntry entry) => entry.Open && entry.Color != Ui.Thread ? Ui.Ink : Ui.Light;

        /// <summary>Món chưa mở thì chỉ hiện bóng đen.</summary>
        static void DrawCodexPicture(Transform parent, CodexEntry entry, float x, float y, float width, float height)
        {
            var image = Art.Picture(parent, entry.Picture, x, y, width, height);
            if (!entry.Open) image.color = new Color(0, 0, 0, 0.6f);
        }

        void DrawCodexDetail(CodexEntry entry, Action refresh)
        {
            var card = Ui.Panel("Detail", root, 1380, 110, 520, 900, Ui.Paper).Page().transform;
            var picture = Ui.Panel("Frame", card, 110, 40, 300, 280, entry.Open ? entry.Color : Ui.EmptySlot).Scrap().transform;
            if (entry.Picture != null) DrawCodexPicture(picture, entry, 20, 15, 260, 250);
            else Ui.Label(picture, entry.Open ? entry.Name : "?", 10, 0, 280, 280, entry.Open ? 44 : 120, InkOn(entry), style: FontStyle.Bold);
            Ui.Stitches(card, 160, 332, 200, false);
            Ui.Label(card, entry.Open ? entry.Name : entry.LockedName, 20, 350, 480, 56, 38, Ui.Ink, style: FontStyle.Bold).Shrink(22);
            bool selling = entry.ForSale != null;
            if (entry.Readable) Ui.Label(card, entry.Text, 45, 420, 430, selling ? 230 : 290, 23, Ui.Ink, TextAnchor.UpperLeft).Shrink(14);
            float sourceY = selling ? 660 : entry.Open ? 724 : 430;
            Ui.Label(card, entry.Readable ? "Tìm ở đâu" : "Cách mở", 45, sourceY, 430, 32, 22, Ui.Thread, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(card, entry.Source, 45, sourceY + 36, 430, 110, 21, Ui.Ink, TextAnchor.UpperLeft).Shrink(14);
            if (!selling) return;
            int price = Unlocks.PriceOf(entry.ForSale);
            if (!profile.CanUnlock(entry.ForSale))
            {
                Ui.Label(card, $"Mở khóa cần {price} ADN, còn thiếu {price - profile.Dna}", 45, 812, 430, 60, 22, Ui.Thread, style: FontStyle.Bold);
                return;
            }
            Ui.Button(card, $"Mở khóa: {price} ADN", 85, 812, 350, 64, () =>
            {
                if (!profile.Unlock(entry.ForSale)) return;
                ProfileStore.Save(profile);
                Sounds.Play(Sound.Ability);
                refresh();
            }, size: 26);
        }
    }
}