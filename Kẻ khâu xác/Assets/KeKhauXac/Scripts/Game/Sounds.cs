using System;
using System.Collections.Generic;
using KeKhauXac.Core;
using UnityEngine;

namespace KeKhauXac.Game
{
    enum Sound
    {
        Turn, BattleStart, AllyDeath, Hurt, OwnDeath, EnemyDeath, AllyHealed,
        Hit, Block, Dodge, Heal, Drain, Death, Break, Summon, Revive, Ability, Evolve, Combo, Move,
        Click, Sew, Rip, Buy, Win, Lose, Hover
    }

    /// <summary>
    /// Âm thanh của game, tự tạo bằng công thức nên không cần file nào. Mỗi loại kích hoạt một tiếng riêng.
    /// Muốn đổi một tiếng thì sửa công thức của nó trong Wave.
    /// </summary>
    static class Sounds
    {
        const int Rate = 22050;
        const float Volume = 0.5f, HoverVolume = 0.08f, HoverGap = 0.07f;

        static readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();
        // Mỗi nguồn chỉ có một cao độ, nên cần vài nguồn để các tiếng chồng lên nhau.
        static readonly AudioSource[] sources = new AudioSource[8];
        static int next;
        // Tiếng rê có nguồn riêng, để lướt chuột không làm lạc giọng tiếng khác đang phát.
        static AudioSource hoverSource;
        static float lastHover;

        public static bool Muted;

        public static void Init(GameObject host)
        {
            for (int i = 0; i < sources.Length; i++)
            {
                sources[i] = host.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
            }
            hoverSource = host.AddComponent<AudioSource>();
            hoverSource.playOnAwake = false;
        }

        public static void Play(Sound sound, float pitch = 1)
        {
            var source = sources[next];
            if (Muted || source == null) return;
            next = (next + 1) % sources.Length;
            source.pitch = pitch;
            source.PlayOneShot(ClipOf(sound), Volume);
        }

        /// <summary>Tiếng tách rất nhỏ khi rê vào thứ bấm được. Lướt nhanh qua nhiều ô thì chỉ kêu thưa.</summary>
        public static void PlayHover()
        {
            if (Muted || hoverSource == null || Mathf.Abs(Time.unscaledTime - lastHover) < HoverGap) return;
            lastHover = Time.unscaledTime;
            hoverSource.PlayOneShot(ClipOf(Sound.Hover), HoverVolume);
        }

        public static Sound Of(Trigger trigger)
        {
            switch (trigger)
            {
                case Trigger.OnBattleStart: return Sound.BattleStart;
                case Trigger.OnAllyDeath: return Sound.AllyDeath;
                case Trigger.OnHit: return Sound.Hurt;
                case Trigger.OnDeath: return Sound.OwnDeath;
                case Trigger.OnEnemyDeath: return Sound.EnemyDeath;
                case Trigger.OnAllyHealed: return Sound.AllyHealed;
                default: return Sound.Turn;
            }
        }

        static AudioClip ClipOf(Sound sound)
        {
            if (clips.TryGetValue(sound, out var clip) && clip != null) return clip;
            var samples = Render(sound);
            clip = AudioClip.Create(sound.ToString(), samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clips[sound] = clip;
        }

        /// <summary>Tính cả tiếng một lần, chỉnh cho mọi tiếng to bằng nhau, và tắt dần ở cuối để không bị lách tách.</summary>
        public static float[] Render(Sound sound)
        {
            var samples = new float[(int)(LengthOf(sound) * Rate)];
            var noise = new System.Random((int)sound + 1);
            float rough = 0, peak = 0.0001f;
            for (int i = 0; i < samples.Length; i++)
            {
                // Tiếng rè đã lọc bớt phần chói.
                rough += ((float)noise.NextDouble() * 2 - 1 - rough) * 0.35f;
                samples[i] = Wave(sound, (float)i / Rate, rough);
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            const int fade = 200;
            for (int i = 0; i < samples.Length; i++) samples[i] *= 0.8f / peak * Mathf.Min(1, (samples.Length - 1 - i) / (float)fade);
            return samples;
        }

        static float LengthOf(Sound sound)
        {
            switch (sound)
            {
                case Sound.Hover: return 0.03f;
                case Sound.Click: return 0.05f;
                case Sound.Turn:
                case Sound.Dodge:
                case Sound.Move:
                case Sound.Hit:
                case Sound.Drain: return 0.18f;
                case Sound.Evolve:
                case Sound.Win:
                case Sound.Lose: return 1.1f;
                case Sound.OwnDeath:
                case Sound.Revive: return 0.7f;
                default: return 0.4f;
            }
        }

        static float Tone(float frequency, float t, float decay) => t < 0 ? 0 : Mathf.Sin(2 * Mathf.PI * frequency * t) * Mathf.Exp(-decay * t);

        /// <summary>Nốt trượt từ tần số này sang tần số kia.</summary>
        static float Slide(float from, float to, float seconds, float t, float decay) =>
            Mathf.Sin(2 * Mathf.PI * (from * t + (to - from) * t * t / (2 * seconds))) * Mathf.Exp(-decay * t);

        /// <summary>Các nốt nối nhau, cách đều một khoảng.</summary>
        static float Notes(float t, float gap, float decay, params float[] frequencies)
        {
            float sum = 0;
            for (int i = 0; i < frequencies.Length; i++) sum += Tone(frequencies[i], t - i * gap, decay);
            return sum;
        }

        static float Wave(Sound sound, float t, float noise)
        {
            switch (sound)
            {
                // Bảy loại kích hoạt
                case Sound.Turn: return Tone(196, t, 28) + Tone(392, t, 45) * 0.5f;
                case Sound.BattleStart: return (Slide(320, 140, 0.4f, t, 9) + noise * 0.6f * Mathf.Exp(-12 * t)) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 32 * t));
                case Sound.AllyDeath: return Tone(880, t, 9) + Tone(1318, t, 12) * 0.6f;
                case Sound.Hurt: return Slide(160, 80, 0.4f, t, 12) + noise * Mathf.Exp(-18 * t);
                case Sound.OwnDeath: return Tone(73, t, 5) + Tone(110, t, 6) * 0.7f + Tone(233, t, 9) * 0.3f;
                case Sound.EnemyDeath: return Slide(330, 560, 0.4f, t, 5) + Slide(332, 566, 0.4f, t, 5) * 0.6f;
                case Sound.AllyHealed: return Notes(t, 0.09f, 14, 659, 988);

                // Trong trận
                case Sound.Hit: return Slide(150, 60, 0.18f, t, 20) + noise * 0.9f * Mathf.Exp(-35 * t);
                case Sound.Block: return Tone(520, t, 14) + Tone(1170, t, 18) * 0.6f + Tone(1830, t, 24) * 0.4f;
                case Sound.Dodge: return noise * Mathf.Sin(Mathf.PI * Mathf.Min(1, t / 0.18f));
                case Sound.Heal: return Notes(t, 0.07f, 12, 523, 784);
                case Sound.Drain: return Slide(260, 170, 0.18f, t, 14);
                case Sound.Death: return Slide(200, 45, 0.4f, t, 7) + noise * 0.8f * Mathf.Exp(-10 * t);
                case Sound.Break: return noise * (Mathf.Exp(-40 * t) + (t > 0.09f ? Mathf.Exp(-40 * (t - 0.09f)) : 0));
                case Sound.Summon: return Slide(70, 150, 0.4f, t, 4) + noise * 0.4f * Mathf.Exp(-6 * t);
                case Sound.Revive: return Slide(110, 440, 0.7f, t, 3) + Slide(165, 660, 0.7f, t, 4) * 0.5f;
                case Sound.Ability: return Notes(t, 0.06f, 11, 440, 554, 659);
                case Sound.Evolve: return Notes(t, 0.11f, 5, 220, 330, 440, 554, 659);
                case Sound.Combo: return Notes(t, 0, 7, 262, 330, 392);
                case Sound.Move: return Slide(240, 420, 0.18f, t, 10);

                // Bàn khâu
                case Sound.Hover: return Tone(1100, t, 180);
                case Sound.Click: return Tone(620, t, 70);
                case Sound.Sew: return noise * 0.7f * (Mathf.Exp(-50 * t) + (t > 0.12f ? Mathf.Exp(-50 * (t - 0.12f)) : 0)) + Notes(t, 0.12f, 30, 300, 360);
                case Sound.Rip: return noise * Mathf.Exp(-7 * t) * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 45 * t));
                case Sound.Buy: return Notes(t, 0.08f, 16, 988, 1318);

                // Kết quả
                case Sound.Win: return Notes(t, 0.14f, 4, 262, 330, 392, 523);
                default: return Notes(t, 0.2f, 4, 262, 233, 196, 131);
            }
        }
    }
}