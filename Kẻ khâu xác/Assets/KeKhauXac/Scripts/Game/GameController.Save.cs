using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>Lưu và chơi tiếp run đang dở, cùng hai nút ở góc trên bên trái.</summary>
    public sealed partial class GameController
    {
        bool HasSavedRun => profile.SavedRun != null && profile.SavedRun.Version == RunSave.CurrentVersion;

        /// <summary>Mở lại run đang dở. Run lưu từ bản game cũ không mở được thì quay về chọn cơ thể.</summary>
        void ContinueRun()
        {
            var loaded = Run.Load(profile.SavedRun);
            if (loaded == null)
            {
                profile.SavedRun = new RunSave();
                ProfileStore.Save(profile);
                ShowStart();
                return;
            }
            lastEncounter = loaded.Encounter;
            EnterRun(loaded);
        }

        void EnterRun(Run entered)
        {
            run = entered;
            squad = run.Squad;
            selected = 0;
            waiting = null;
            eventNews = "";
            ShowNext();
        }

        /// <summary>Chép run vào tiến trình, chưa ghi ra file. Run đã xong thì xóa bản lưu.</summary>
        void StoreRun()
        {
            bool over = run.Phase == RunPhase.Won || run.Phase == RunPhase.Lost;
            profile.SavedRun = over ? new RunSave() : run.Save();
        }

        void SaveRun()
        {
            if (run == null) return;
            StoreRun();
            ProfileStore.Save(profile);
        }

        void OnApplicationQuit() => SaveRun();

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveRun();
        }

        void LeaveRun()
        {
            SaveRun();
            run = null;
            ShowMenu();
        }

        /// <summary>Nút Về menu và nút tắt tiếng, có ở mọi màn hình trong run.</summary>
        void DrawCorner(float x)
        {
            Ui.Button(root, "Về menu", x, 6, 108, 36, LeaveRun, Ui.EmptySlot, 17);
            Text label = null;
            var sound = Ui.Button(root, "", x + 114, 6, 150, 36, () =>
            {
                profile.Muted = Sounds.Muted = !Sounds.Muted;
                ProfileStore.Save(profile);
                label.text = SoundLabel;
            }, Ui.EmptySlot, 17);
            sound.name = "Button Âm thanh";
            label = sound.GetComponentInChildren<Text>();
            label.text = SoundLabel;
        }

        static string SoundLabel => Sounds.Muted ? "Âm thanh: tắt" : "Âm thanh: bật";
    }
}