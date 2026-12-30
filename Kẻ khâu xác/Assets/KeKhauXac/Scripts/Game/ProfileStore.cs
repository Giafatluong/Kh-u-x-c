using System;
using System.IO;
using System.Threading;
using KeKhauXac.Core;
using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>Lưu tiến trình giữa các run thành một file JSON trong thư mục dữ liệu của game.</summary>
    static class ProfileStore
    {
        /// <summary>Bài kiểm tra đổi đường dẫn này để không đụng vào tiến trình thật.</summary>
        public static string FilePath = Path.Combine(Application.persistentDataPath, "tien-trinh.json");

        /// <summary>File có đó mà không mở được thì không ghi đè trong lần chơi này.</summary>
        static bool locked;

        public static Profile Load() => Read().Prepare();

        static Profile Read()
        {
            locked = false;
            if (!File.Exists(FilePath)) return new Profile();
            try
            {
                return JsonUtility.FromJson<Profile>(File.ReadAllText(FilePath)) ?? new Profile();
            }
            catch (ArgumentException e)
            {
                // File hỏng: cất sang bên để còn cứu được, rồi bắt đầu lại.
                var broken = FilePath + ".hong";
                try
                {
                    File.Copy(FilePath, broken, true);
                    Debug.LogWarning($"Tiến trình bị hỏng, đã cất vào {broken}: {e.Message}");
                }
                catch (Exception copy) when (copy is IOException || copy is UnauthorizedAccessException)
                {
                    locked = true;
                    Debug.LogWarning($"Tiến trình bị hỏng và không cất được, lần chơi này sẽ không lưu: {copy.Message}");
                }
                return new Profile();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                locked = true;
                Debug.LogWarning($"Không mở được tiến trình ở {FilePath}, lần chơi này sẽ không lưu: {e.Message}");
                return new Profile();
            }
        }

        /// <summary>Trình diệt virus hay chỉ mục của Windows có thể giữ file trong chốc lát, nên thử lại vài lần.</summary>
        const int SaveTries = 10;
        const int RetryDelayMs = 40;

        public static void Save(Profile profile)
        {
            if (locked) return;
            for (int left = SaveTries - 1; ; left--)
            {
                try
                {
                    // Ghi ra file tạm trước, để mất điện giữa chừng không làm hỏng tiến trình cũ.
                    var temp = FilePath + ".tmp";
                    File.WriteAllText(temp, JsonUtility.ToJson(profile, true));
                    if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                    else File.Move(temp, FilePath);
                    return;
                }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
                {
                    if (left == 0)
                    {
                        Debug.LogWarning($"Không lưu được tiến trình vào {FilePath}: {e.Message}");
                        return;
                    }
                    Thread.Sleep(RetryDelayMs);
                }
            }
        }
    }
}
