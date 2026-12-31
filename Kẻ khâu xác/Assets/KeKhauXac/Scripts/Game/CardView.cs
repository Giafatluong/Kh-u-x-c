using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>Lá bài trên sân, dùng cho cả zombie lẫn địch. Trùm và đệ của trùm có lá bài to hơn.</summary>
    sealed class CardView : MonoBehaviour
    {
        public const float Width = 200, Height = 270;
        public const float BigWidth = 260, BigHeight = 330;
        const float HpHeight = 16, HpBottom = 12, FeetBottom = 32, HpSide = 12;

        static readonly Color FlashColor = new Color(1, 0.96f, 0.8f, 0.75f);

        Text hpText;
        Image hpBar;
        ZombieBuild build;
        Figure.View figure = new Figure.View();
        /// <summary>Những ô hỏng thêm trong trận.</summary>
        readonly HashSet<SewSlot> broken = new HashSet<SewSlot>();
        RectTransform body;
        int maxHp;
        float width, height;
        Vector2 home;
        RectTransform rect;

        /// <summary>Con này đã rã mảnh, lá bài không còn thấy nữa.</summary>
        public bool IsTorn { get; private set; }

        public static bool IsBig(EnemyDef enemy) => enemy != null && (enemy.IsBoss || enemy.IsMinion);

        /// <summary>X và y là góc trên bên trái. Lá bài thu nhỏ thì vẫn giữ nguyên bố cục bên trong.</summary>
        public static CardView Create(Transform parent, float x, float y, ZombieBuild build, AbilitySet abilities, int slot, float scale = 1)
        {
            var view = CreateBase(parent, new Vector2(x + Width * scale / 2, y + Height * scale / 2), build.Name, null, scale);
            view.build = build;
            view.DrawZombie();
            view.SetMaxHp(abilities.MaxHpOf(build, slot));
            return view;
        }

        /// <summary>Center là tâm của ô, vì ô của trùm rộng hơn lá bài thường.</summary>
        public static CardView Create(Transform parent, Vector2 center, EnemyDef enemy, int face, int maxHp, int bonusDamage = 0, float scale = 1)
        {
            var view = CreateBase(parent, center, enemy.Name, enemy, scale);
            var drawn = Figure.Of(enemy, face);
            if (drawn.IsEmpty) Ui.Label(view.body, enemy.CardText(bonusDamage), 14, 40, view.width - 28, view.height - 90, 18, Ui.Ink);
            else view.figure = drawn.Draw(view.body, view.width / 2, view.height - FeetBottom);
            view.SetMaxHp(maxHp);
            return view;
        }

        static CardView CreateBase(Transform parent, Vector2 center, string title, EnemyDef enemy, float scale)
        {
            float width = IsBig(enemy) ? BigWidth : Width, height = IsBig(enemy) ? BigHeight : Height;
            var image = Ui.Panel("Card " + title, parent, center.x - width / 2, center.y - height / 2, width, height, Ui.Paper).CardPaper(enemy);
            var view = image.gameObject.AddComponent<CardView>();
            view.width = width;
            view.height = height;
            view.rect = image.rectTransform;
            view.rect.localScale = new Vector3(scale, scale, 1);
            view.home = view.rect.anchoredPosition;
            view.body = Ui.Rect("Body", image.transform, 0, 0, width, height);
            Ui.Label(image.transform, title, 12, 6, width - 24, 24, 18, Ui.Ink, style: FontStyle.Bold).Shrink(12);
            return view;
        }

        // ---------- Zombie ----------

        void DrawZombie()
        {
            Ui.Clear(body);
            // Não và Gen không thấy được trên người, nên nằm ở hai bên chân.
            DrawIcons(8, SewSlot.Brain, SewSlot.Brain2);
            DrawIcons(width - 46, SewSlot.Gene1, SewSlot.Gene2);
            var drawn = Figure.Of(build, broken);
            figure = drawn.IsEmpty ? new Figure.View() : drawn.Draw(body, width / 2, height - FeetBottom);
        }

        void DrawIcons(float x, params SewSlot[] slots)
        {
            float y = height - FeetBottom - 46;
            foreach (var slot in slots)
            {
                if (build[slot] == null) continue;
                var picture = Art.Of(build[slot]);
                if (picture == null) Ui.Label(body, build[slot].Name, x, y, 38, 44, 11, Ui.Ink);
                else if (build.IsBroken(slot) || broken.Contains(slot)) Art.Picture(body, picture, x, y, 38, 46).color = new Color(0, 0, 0, 0.45f);
                else Art.Picture(body, picture, x, y, 38, 46);
                y -= 48;
            }
        }

        /// <summary>Mảnh đã hỏng thì tối đi, mất Chân thì chỉ còn chân cụt.</summary>
        public void MarkBroken(SewSlot slot)
        {
            if (broken.Add(slot) && build != null) DrawZombie();
        }

        /// <summary>Lá bài dựng lại khi sống dậy thì vẫn hỏng những phần đã hỏng.</summary>
        public void CopyBrokenFrom(CardView old)
        {
            foreach (var slot in old.broken.ToList()) MarkBroken(slot);
        }

        // ---------- Máu ----------

        void SetMaxHp(int value)
        {
            float y = height - HpBottom - HpHeight;
            Ui.Panel("HpBack", transform, HpSide - 2, y - 2, width - HpSide * 2 + 4, HpHeight + 4, Ui.Ink).raycastTarget = false;
            hpBar = Ui.Panel("Hp", transform, HpSide, y, width - HpSide * 2, HpHeight, Ui.Thread);
            hpBar.raycastTarget = false;
            hpBar.rectTransform.pivot = new Vector2(0, 0.5f);
            hpBar.rectTransform.anchoredPosition = new Vector2(HpSide, -y - HpHeight / 2);
            hpText = Ui.Label(transform, "", HpSide, y, width - HpSide * 2, HpHeight, 15, Ui.Light, style: FontStyle.Bold);
            SetHp(value, value);
        }

        public void SetHp(int hp) => SetHp(hp, maxHp);

        public void SetHp(int hp, int max)
        {
            maxHp = Mathf.Max(1, max);
            hpText.text = $"{hp}/{maxHp}";
            hpBar.rectTransform.sizeDelta = new Vector2((width - HpSide * 2) * Mathf.Clamp01((float)hp / maxHp), HpHeight);
        }

        // ---------- Chuyển động ----------

        /// <summary>Phủ bóng trắng lên các mảnh để chúng lóe sáng.</summary>
        static List<GameObject> Flash(List<Image> images)
        {
            var flashes = new List<GameObject>();
            foreach (var image in images)
            {
                if (image == null) continue;
                var size = image.rectTransform.sizeDelta;
                var flash = Ui.Panel("Flash", image.transform, 0, 0, size.x, size.y, FlashColor);
                flash.sprite = Art.White(image.sprite);
                flash.raycastTarget = false;
                flashes.Add(flash.gameObject);
            }
            return flashes;
        }

        static void EndFlash(List<GameObject> flashes)
        {
            foreach (var flash in flashes)
                if (flash != null) Destroy(flash);
        }

        /// <summary>Đầu sáng trước, để thấy vì sao nó ra đòn.</summary>
        public IEnumerator FlashHead(BattleClock clock)
        {
            var flashes = Flash(figure.Heads);
            yield return clock.Wait(0.3f);
            EndFlash(flashes);
        }

        public IEnumerator Lunge(BattleClock clock, Vector2 direction)
        {
            var flashes = Flash(figure.Arms);
            yield return Animate(clock, 0.24f, t => rect.anchoredPosition = home + direction * (Mathf.Sin(t * Mathf.PI) * 45));
            rect.anchoredPosition = home;
            EndFlash(flashes);
        }

        /// <summary>Trượt sang ô khác trên sân.</summary>
        public IEnumerator MoveTo(BattleClock clock, Vector2 center)
        {
            var from = home;
            home = new Vector2(center.x, -center.y);
            yield return Animate(clock, 0.3f, t => rect.anchoredPosition = Vector2.Lerp(from, home, Mathf.SmoothStep(0, 1, t)));
        }

        public IEnumerator Shake(BattleClock clock)
        {
            yield return Animate(clock, 0.28f, t => rect.anchoredPosition = home + new Vector2(Mathf.Sin(t * 40) * 9 * (1 - t), 0));
            rect.anchoredPosition = home;
        }

        public IEnumerator FloatText(BattleClock clock, string text, Color color)
        {
            var label = Ui.Label(transform, text, 0, 90, width, 50, 40, color, style: FontStyle.Bold);
            label.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var start = label.rectTransform.anchoredPosition;
            yield return Animate(clock, 0.6f, t => label.rectTransform.anchoredPosition = start + Vector2.up * (t * 50));
            Destroy(label.gameObject);
        }

        /// <summary>Đứt chỉ: từng mảnh rơi ra rồi lá bài mờ đi.</summary>
        public IEnumerator Tear(BattleClock clock)
        {
            IsTorn = true;
            var group = gameObject.AddComponent<CanvasGroup>();
            if (figure.Threads != null) figure.Threads.SetActive(false);
            var pieces = figure.All.Where(p => p != null).Select(p => p.rectTransform).ToArray();
            var starts = pieces.Select(p => p.anchoredPosition).ToArray();
            yield return Animate(clock, 0.45f, t =>
            {
                for (int i = 0; i < pieces.Length; i++)
                {
                    if (pieces[i] == null) continue;
                    float side = i % 2 == 0 ? 1 : -1;
                    pieces[i].anchoredPosition = starts[i] + new Vector2(side * 40 * t, -90 * t * t);
                    pieces[i].localRotation = Quaternion.Euler(0, 0, side * -50 * t);
                }
                group.alpha = 1 - t;
            });
            group.alpha = 0;
            // Lá bài đã tan thì không được chắn chuột của con khác.
            group.blocksRaycasts = false;
        }

        static IEnumerator Animate(BattleClock clock, float duration, System.Action<float> apply)
        {
            for (float time = 0; time < duration; time += clock.Delta)
            {
                apply(time / duration);
                yield return null;
            }
            apply(1);
        }
    }

    /// <summary>Đồng hồ chung của trận đấu: tốc độ và tạm dừng.</summary>
    sealed class BattleClock
    {
        public float Speed = 1;
        public bool Paused;

        public float Delta => Paused ? 0 : Time.deltaTime * Speed;

        public IEnumerator Wait(float seconds)
        {
            for (float time = 0; time < seconds; time += Delta) yield return null;
        }
    }
}
