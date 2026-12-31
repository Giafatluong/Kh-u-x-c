using System.Linq;
using KeKhauXac.Core;
using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>Màn sự kiện trước trận. Bố cục theo Docs/UI.md, phần Trận sự kiện.</summary>
    public sealed partial class GameController
    {
        /// <summary>Lựa chọn đang chờ bấm vào một zombie.</summary>
        EventChoice waiting;
        /// <summary>Tin mới sau lựa chọn, ví dụ tìm được Tay trái.</summary>
        string eventNews = "";

        void ShowEvent()
        {
            var gameEvent = run.Event;
            bool done = run.EventResult != "";
            Ui.Clear(root);
            DrawCorner(20);
            Ui.Label(root, gameEvent.Name, 460, 20, 1000, 60, 44, Ui.Light, style: FontStyle.Bold);

            var page = Ui.Panel("Story", root, 160, 130, 760, 560, Ui.Paper).Page().transform;
            Ui.Label(page, gameEvent.Story, 70, 60, 620, done ? 200 : 380, 28, Ui.Ink);
            if (done)
            {
                Ui.Stitches(page, 230, 275, 300, false);
                Ui.Label(page, run.EventResult + (eventNews == "" ? "" : "\n\n" + eventNews), 70, 300, 620, 220, 26, Ui.Thread, style: FontStyle.Bold).Shrink(16);
            }
            else if (gameEvent.HidesLeftArm && !profile.Has(HiddenPart.LeftArm))
                Ui.Label(page, "Một sợi chỉ đỏ đứt vương ở đây: sự kiện này còn giấu một phần cơ thể của bạn.", 70, 460, 620, 60, 20, Ui.Thread);

            if (done) Ui.Button(root, "Vào bàn khâu", 1200, 370, 320, 76, () => { waiting = null; run.LeaveEvent(); ShowNext(); }, size: 30);
            else
                for (int i = 0; i < gameEvent.Choices.Length; i++) DrawChoice(gameEvent.Choices[i], i);

            Ui.Label(root, waiting != null && !done ? "Bấm vào con bạn chọn" : "Bầy của bạn", 0, 736, ScreenWidth, 30, 20, waiting != null && !done ? Ui.Warning : Ui.Muted);
            for (int i = 0; i < squad.Length; i++) DrawEventZombie(i, done);
        }

        void DrawChoice(EventChoice choice, int index)
        {
            float y = 130 + index * 194;
            bool open = run.CanChoose(choice);
            if (choice == waiting) Ui.Panel("Picked", root, 954, y - 6, 812, 184, Ui.Warning);
            var card = Ui.Panel("Choice " + index, root, 960, y, 800, 172, open ? Ui.PanelColor : Ui.EmptySlot);
            Ui.Label(card.transform, choice.Text, 24, 14, 752, 46, 30, open ? Ui.Light : Ui.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);
            string price = open ? choice.Price + "." : choice.Meat > run.Meat ? $"{choice.Price}. Bạn chỉ có {run.Meat} Thịt." : "Bầy phải có ít nhất 2 zombie hoàn chỉnh.";
            Ui.Label(card.transform, price, 24, 64, 752, 94, 22, open ? Ui.Paper : Ui.Muted, TextAnchor.UpperLeft);
            if (!open) return;
            Feel.Sheet(card);
            card.gameObject.AddComponent<DragSource>().Clicked = () =>
            {
                Sounds.Play(Sound.Click);
                if (choice.NeedsZombie)
                {
                    waiting = choice == waiting ? null : choice;
                    ShowEvent();
                }
                else TakeChoice(choice, -1);
            };
        }

        void DrawEventZombie(int index, bool done)
        {
            float x = 324 + index * ColumnWidth;
            var build = squad[index];
            bool pickable = !done && waiting != null && run.CanChoose(waiting, index);
            if (pickable) Ui.Panel("Pickable", root, x - 4, 766, CardView.Width + 8, CardView.Height + 8, Ui.Warning);
            if (build.IsEmpty)
            {
                Ui.Panel("Empty", root, x, 770, CardView.Width, CardView.Height, Ui.EmptySlot).raycastTarget = false;
                return;
            }
            var card = CardView.Create(root, x, 770, build, run.Abilities, index);
            if (!pickable) return;
            Feel.Card(card);
            card.gameObject.AddComponent<DragSource>().Clicked = () => TakeChoice(waiting, index);
        }

        void TakeChoice(EventChoice choice, int zombie)
        {
            if (!run.Choose(choice, zombie)) return;
            Sounds.Play(choice.Sacrifices ? Sound.Rip : Sound.Ability);
            waiting = null;
            eventNews = string.Join("\n", profile.Record(run, choice));
            // Lưu ngay, để thoát ra vào lại không đổi được kết quả.
            SaveRun();
            ShowEvent();
        }
    }
}