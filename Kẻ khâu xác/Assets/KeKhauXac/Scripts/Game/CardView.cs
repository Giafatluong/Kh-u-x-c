using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>Lá bài nhỏ trên sân, dùng cho cả zombie lẫn địch.</summary>
    sealed class CardView : MonoBehaviour
    {
        public const float Width = 200;
        public const float Height = 206;

        Text hpText;
        Image hpBar;
        // Mảnh sáng lên khi ra đòn, và mảnh sáng lên khi đánh. Địch có hình thì cả hai là bức chân dung.
        Image[] heads;
        Image[] arms;
        // Màu lúc bình thường của từng mảnh, để trả lại sau khi sáng lên.
        readonly Dictionary<Image, Color> restColors = new Dictionary<Image, Color>();
        readonly Dictionary<SewSlot, Image> pieces = new Dictionary<SewSlot, Image>();
        readonly HashSet<SewSlot> broken = new HashSet<SewSlot>();
        int maxHp;
        Vector2 home;
        RectTransform rect;
        Image paper;

        public static CardView Create(Transform parent, float x, float y, ZombieBuild build, AbilitySet abilities, int slot)
        {
            var view = CreateBase(parent, x, y, build.Name, Ui.Paper);
            view.paper.ZombieCard();
            view.AddZombie(build);
            view.SetMaxHp(abilities.MaxHpOf(build, slot));
            return view;
        }

        /// <summary>Con này đã rã mảnh, lá bài không còn thấy nữa.</summary>
        public bool IsTorn { get; private set; }

        void AddZombie(ZombieBuild build)
        {
            var headSlots = new[] { SewSlot.Head, SewSlot.Head2 }.Where(s => build[s] != null).ToArray();
            AddBody(
                headSlots.Select(s => build[s].Name.Replace("Đầu ", "")).ToArray(), headSlots.Select(s => build[s]).ToArray(),
                build[SewSlot.Torso]?.Name.Replace("Thân ", ""), build[SewSlot.Torso], build[SewSlot.Torso2] == null ? 76 : 37);
            for (int i = 0; i < headSlots.Length; i++) pieces[headSlots[i]] = heads[i];

            var armList = new List<Image>();
            foreach (var slot in new[] { SewSlot.Arm, SewSlot.Arm2 })
                if (build[slot] != null) armList.Add(pieces[slot] = AddArm(build[slot].Short, build[slot], slot == SewSlot.Arm2));
            arms = armList.ToArray();

            var legSlots = new[] { SewSlot.Leg, SewSlot.Leg2 }.Where(s => build[s] != null).ToArray();
            float legWidth = 76f / Mathf.Max(1, legSlots.Length);
            for (int i = 0; i < legSlots.Length; i++)
                pieces[legSlots[i]] = Piece(build[legSlots[i]].Name, build[legSlots[i]], 62 + i * legWidth, 140, legWidth - i, 38, Ui.ColorOf(PartKind.Leg));
            if (legSlots.Length > 0) Ui.Stitches(transform, 76, 139, 48, false);

            foreach (var slot in new[] { SewSlot.Brain, SewSlot.Brain2 })
                if (build[slot] != null) pieces[slot] = Piece(build[slot].Name, build[slot], slot == SewSlot.Brain ? 4 : 158, 30, 38, 48, Ui.ColorOf(PartKind.Brain));

            var torso2 = build[SewSlot.Torso2];
            if (torso2 != null) pieces[SewSlot.Torso2] = Piece(torso2.Name, torso2, 101, 82, 37, 56, Ui.ColorOf(PartKind.Torso));

            var genes = new[] { build[SewSlot.Gene1], build[SewSlot.Gene2] };
            for (int i = 0; i < genes.Length; i++)
            {
                if (genes[i] == null) continue;
                if (Art.Of(genes[i]) != null) Art.Picture(transform, Art.Of(genes[i]), 140 + i * 29, 139, 27, 38);
                else Ui.Label(transform, genes[i].Name, 140 + i * 29, 139, 27, 38, 11, Ui.Ink);
            }
            foreach (var slot in ZombieBuild.AllSlots)
                if (build.IsBroken(slot)) MarkBroken(slot);
        }

        /// <summary>Mảnh đã hỏng thì tối đi.</summary>
        public void MarkBroken(SewSlot slot)
        {
            broken.Add(slot);
            if (!pieces.TryGetValue(slot, out var piece)) return;
            restColors[piece] = Ui.Dim(restColors[piece]);
            piece.Paint(restColors[piece]);
        }

        /// <summary>Lá bài dựng lại khi sống dậy thì vẫn hỏng những phần đã hỏng.</summary>
        public void CopyBrokenFrom(CardView old)
        {
            foreach (var slot in old.broken.Except(broken).ToList()) MarkBroken(slot);
        }

        public static Color PaperOf(EnemyDef enemy) =>
            enemy.IsBoss || enemy.IsMinion ? Ui.BossPaper : enemy.IsMutant ? Ui.MutantPaper : Ui.EnemyPaper;

        public static CardView Create(Transform parent, float x, float y, EnemyDef enemy, int maxHp)
        {
            var view = CreateBase(parent, x, y, enemy.Name, PaperOf(enemy));
            view.paper.EnemyCard();
            var portrait = Art.Of(enemy);
            if (portrait != null) view.AddPortrait(portrait);
            else
            {
                view.AddBody(new[] { "đến lượt" }, new PartDef[1], "", null);
                view.arms = new[] { view.AddArm("đòn", null, true) };
            }
            Ui.Label(view.transform, enemy.CardText, 6, 140, Width - 12, 36, 14, Ui.Ink);
            view.SetMaxHp(maxHp);
            return view;
        }

        static CardView CreateBase(Transform parent, float x, float y, string title, Color paper)
        {
            var image = Ui.Panel("Card " + title, parent, x, y, Width, Height, paper);
            var view = image.gameObject.AddComponent<CardView>();
            view.paper = image;
            view.rect = image.rectTransform;
            view.home = view.rect.anchoredPosition;
            Ui.Label(image.transform, title, 4, 4, Width - 8, 24, 17, Ui.Ink, style: FontStyle.Bold);
            return view;
        }

        void AddPortrait(Sprite portrait)
        {
            // Nền trong suốt, chỉ sáng lên khi con này ra đòn.
            var piece = Ui.Panel("Piece", transform, 40, 30, 120, 108, Color.clear);
            piece.raycastTarget = false;
            Art.Picture(piece.transform, portrait, 0, 0, 120, 108);
            restColors[piece] = Color.clear;
            heads = arms = new[] { piece };
        }

        /// <summary>Đầu và Thân. Bộ phận có hình thì vẽ hình, không thì viết chữ.</summary>
        void AddBody(string[] headTexts, PartDef[] headParts, string torsoText, PartDef torso, float torsoWidth = 76)
        {
            const float headWidth = 56;
            float headLeft = (Width - headParts.Length * headWidth) / 2;
            heads = headParts.Select((h, i) => Piece(headTexts[i], h, headLeft + i * headWidth, 28, headWidth - 2, 52, Ui.ColorOf(PartKind.Head))).ToArray();
            pieces[SewSlot.Torso] = Piece(torsoText, torso, 62, 82, torsoWidth, 56, Ui.ColorOf(PartKind.Torso));
            Ui.Stitches(transform, 76, 81, 48, false);
        }

        Image AddArm(string text, PartDef part, bool left)
        {
            var arm = Piece(text, part, left ? 4 : 140, 84, 56, 52, Ui.ColorOf(PartKind.Arm), left);
            Ui.Stitches(transform, left ? 61 : 139, 93, 34, true);
            return arm;
        }

        Image Piece(string text, PartDef part, float x, float y, float w, float h, Color color, bool left = false)
        {
            var piece = Ui.Panel("Piece", transform, x, y, w, h, color).Scrap();
            piece.raycastTarget = false;
            restColors[piece] = color;
            var picture = Art.Of(part);
            if (picture != null) Art.Picture(piece.transform, picture, 1, 1, w - 2, h - 2, left != Art.FacesLeft(part));
            else Ui.Label(piece.transform, text ?? "", 1, 0, w - 2, h, 14, Ui.Ink).Shrink(9);
            return piece;
        }

        void SetMaxHp(int value)
        {
            maxHp = Mathf.Max(1, value);
            Ui.Panel("HpBack", transform, 10, 180, Width - 20, 20, Ui.Ink).raycastTarget = false;
            hpBar = Ui.Panel("Hp", transform, 10, 180, Width - 20, 20, Ui.Thread);
            hpBar.raycastTarget = false;
            hpBar.rectTransform.pivot = new Vector2(0, 0.5f);
            hpBar.rectTransform.anchoredPosition = new Vector2(10, -190);
            hpText = Ui.Label(transform, "", 10, 180, Width - 20, 20, 15, Ui.Light, style: FontStyle.Bold);
            SetHp(value);
        }

        public void SetHp(int hp) => SetHp(hp, maxHp);

        public void SetHp(int hp, int max)
        {
            maxHp = Mathf.Max(1, max);
            hpText.text = $"{hp}/{maxHp}";
            hpBar.rectTransform.sizeDelta = new Vector2((Width - 20) * Mathf.Clamp01((float)hp / maxHp), 20);
        }

        /// <summary>Đầu sáng trước, để thấy vì sao nó ra đòn.</summary>
        public IEnumerator FlashHead(BattleClock clock)
        {
            foreach (var head in heads) head.color = Color.white;
            yield return clock.Wait(0.3f);
            foreach (var head in heads) head.Paint(restColors[head]);
        }

        public IEnumerator Lunge(BattleClock clock, Vector2 direction)
        {
            foreach (var arm in arms) arm.color = Color.white;
            yield return Animate(clock, 0.24f, t => rect.anchoredPosition = home + direction * (Mathf.Sin(t * Mathf.PI) * 45));
            rect.anchoredPosition = home;
            foreach (var arm in arms) arm.Paint(restColors[arm]);
        }

        /// <summary>Trượt sang ô khác trên sân.</summary>
        public IEnumerator MoveTo(BattleClock clock, float x, float y)
        {
            var from = home;
            home = new Vector2(x + Width / 2, -y - Height / 2);
            yield return Animate(clock, 0.3f, t => rect.anchoredPosition = Vector2.Lerp(from, home, Mathf.SmoothStep(0, 1, t)));
        }

        public IEnumerator Shake(BattleClock clock)
        {
            yield return Animate(clock, 0.28f, t => rect.anchoredPosition = home + new Vector2(Mathf.Sin(t * 40) * 9 * (1 - t), 0));
            rect.anchoredPosition = home;
        }

        public IEnumerator FloatText(BattleClock clock, string text, Color color)
        {
            var label = Ui.Label(transform, text, 0, 60, Width, 50, 40, color, style: FontStyle.Bold);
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
            var pieces = transform.Cast<Transform>().Where(t => t.name == "Piece").Cast<RectTransform>().ToArray();
            var starts = pieces.Select(p => p.anchoredPosition).ToArray();
            yield return Animate(clock, 0.45f, t =>
            {
                for (int i = 0; i < pieces.Length; i++)
                {
                    float side = i % 2 == 0 ? 1 : -1;
                    pieces[i].anchoredPosition = starts[i] + new Vector2(side * 40 * t, -90 * t * t);
                    pieces[i].localRotation = Quaternion.Euler(0, 0, side * -50 * t);
                }
                group.alpha = 1 - t;
            });
            group.alpha = 0;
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
