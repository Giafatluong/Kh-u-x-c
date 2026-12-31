using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Bàn khâu và phần thưởng của một run. Trận đấu nằm ở GameController.Battle.cs, các màn hình khác ở GameController.Screens.cs.
    /// Tự dựng khi bấm Play ở SampleScene, không cần gắn vào scene.
    /// </summary>
    public sealed partial class GameController : MonoBehaviour
    {
        const float ScreenWidth = 1920, ScreenHeight = 1080;
        const float FieldTop = 76, ColumnWidth = CardView.Width + 12;
        const float CenterX = 460, CenterWidth = 1000;
        const float TileWidth = 163, TileHeight = 94;

        static readonly SewSlot[] BigCardSlots =
        {
            SewSlot.Brain, SewSlot.Gene1, SewSlot.Gene2, SewSlot.Head, SewSlot.Head2,
            SewSlot.Torso, SewSlot.Arm, SewSlot.Arm2, SewSlot.Leg, SewSlot.Torso2, SewSlot.Brain2
        };

        readonly Dictionary<SewSlot, Image> slotImages = new Dictionary<SewSlot, Image>();

        Profile profile;
        Run run;
        ZombieBuild[] squad;
        int selected;
        RectTransform root;
        Text hintLine;
        Text previewHp;
        Text previewSentence;
        // Chỗ vừa thay đổi, để ShowSewing cho nó nảy một nhịp khi dựng lại màn hình.
        SewSlot? changedSlot;
        PartDef changedPart;
        bool changedZombie, justSewn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (SceneManager.GetActiveScene().name == "SampleScene")
                new GameObject("Kẻ Khâu Xác").AddComponent<GameController>();
        }

        void Awake()
        {
            // Máy không bật đồng bộ màn hình thì game vẽ hàng trăm khung hình mỗi giây, nóng máy mà không đẹp hơn.
            Application.targetFrameRate = 60;
            BuildCanvas();
            profile = ProfileStore.Load();
            Sounds.Init(gameObject);
            Sounds.Muted = profile.Muted;
            ShowMenu();
        }

        void StartRun(BodyDef body) => EnterRun(new Run(System.Environment.TickCount, profile.SetupFor(body)));

        void BuildCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ScreenWidth, ScreenHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var backgroundImage = Ui.Panel("Background", canvasObject.transform, 0, 0, 0, 0, Ui.Background);
            if (Art.Background != null)
            {
                backgroundImage.sprite = Art.Background;
                backgroundImage.color = Color.white;
            }
            var background = backgroundImage.rectTransform;
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.anchoredPosition = Vector2.zero;

            root = Ui.Rect("Root", canvasObject.transform, 0, 0, ScreenWidth, ScreenHeight);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;

            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
                events.transform.SetParent(transform, false);
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
        }

        // ---------- Bàn khâu ----------

        void ShowSewing()
        {
            RecordParts();
            // Tắt gốc trong lúc dựng để Unity không tính lại giao diện sau từng mảnh.
            root.gameObject.SetActive(false);
            Ui.Clear(root);
            slotImages.Clear();
            SetBigSlots(run.Encounter.Slots);
            SetField(true);

            Ui.Label(root, "Bàn khâu", 20, 2, 400, 44, 32, Ui.Light, TextAnchor.MiddleLeft, FontStyle.Bold);
            DrawCorner(176);
            DrawEncounterTitle(run.Encounter);
            var title = run.Encounter.IsFinal ? "Trận cuối" : $"Trận {run.FightNumber}/{RunRules.FightCount}     Trùm chặng này: {run.StageBoss.Name}";
            Ui.Label(root, $"{title}     Thua {run.Losses}/{run.MaxLosses}     Thịt {run.Meat}",
                CenterX, 2, CenterWidth, 44, 24, Ui.Paper, style: FontStyle.Bold);
            hintLine = Ui.Label(root, EncounterHint(run.Encounter), CenterX, 46, CenterWidth, 26, 16, Ui.Muted).Shrink(10);

            DrawColumnTitles();
            for (int i = 0; i < Battle.SlotCount; i++) DrawSquadSlot(i);
            DrawEnemies();
            DrawBigCard();
            DrawAbilities(root, CenterX, FieldTop, false);
            DrawCombos();
            DrawShop();
            DrawStash();
            root.gameObject.SetActive(true);
            changedSlot = null;
            changedPart = null;
            changedZombie = justSewn = false;
        }

        /// <summary>Các khả năng đang có: xếp dọc cạnh lá bài lớn, hoặc xếp ngang trong trận.</summary>
        void DrawAbilities(Transform parent, float x, float y, bool horizontal)
        {
            const float height = 100;
            float width = horizontal ? AbilityStep - 6 : 180;
            abilityTiles.Clear();
            foreach (var ability in run.Abilities.Owned)
            {
                // Giấy trơn, vì tờ này nhiều chữ mà mảnh giấy rách có vết ố.
                var tile = Ui.Panel("Ability " + ability.Name, parent, x, y, width, height, Ui.ColorOf(ability.Tier)).Page();
                tile.Paint(Ui.ColorOf(ability.Tier));
                tile.raycastTarget = false;
                abilityTiles[ability] = tile;
                Ui.Label(tile.transform, run.Abilities.NameOf(ability), 10, 6, width - 20, 26, 18, Ui.Ink, style: FontStyle.Bold).Shrink(12);
                Ui.Label(tile.transform, run.Abilities.Describe(ability), 12, 32, width - 24, height - 42, 14, Ui.Ink).Shrink(10);
                if (horizontal) x += AbilityStep;
                else y += height + 8;
            }
        }

        /// <summary>Ba combo gần đủ nhất của zombie đang chọn. Món đang có thì xanh, đủ bộ thì cả ô sáng lên.</summary>
        void DrawCombos()
        {
            const float width = 180, height = 136, gap = 8;
            var build = squad[selected];
            float y = FieldTop;
            foreach (var combo in ComboCatalog.All.OrderByDescending(c => c.CountIn(build)).ThenByDescending(c => c.Parts.Count(p => OwnedCount(p) > 0)).Take(3))
            {
                bool active = combo.IsOn(build);
                var tile = Ui.Panel("Combo " + combo.Name, root, CenterX + 820, y, width, height, active ? Ui.Paper : Ui.EmptySlot);
                tile.raycastTarget = false;
                string held = ColorUtility.ToHtmlStringRGB(Color.Lerp(Ui.Good, Color.white, 0.35f));
                var parts = combo.Parts.Select(p => !active && ComboDef.Has(build, p) ? $"<color=#{held}>{p.Name}</color>" : p.Name);
                Ui.Label(tile.transform, $"{combo.Name} {combo.CountIn(build)}/{ComboDef.NeededBy(build)}", 6, 4, width - 12, 26, 17, active ? Ui.Ink : Ui.Light, style: FontStyle.Bold).Shrink(12);
                Ui.Label(tile.transform, string.Join(", ", parts), 6, 30, width - 12, 44, 14, active ? Ui.Ink : Ui.Muted).Shrink(12);
                Ui.Label(tile.transform, combo.Description, 6, 76, width - 12, height - 80, 14, active ? Ui.Ink : Ui.Light).Shrink(12);
                y += height + gap;
            }
        }

        /// <summary>Khâu món này vào zombie đang chọn thì đủ một combo mới.</summary>
        bool CompletesCombo(PartDef part)
        {
            var build = squad[selected];
            if (!(build.BestSlotFor(part) is SewSlot slot)) return false;
            var preview = build.Clone();
            preview.Sew(slot, part);
            return preview.Combos.Count > build.Combos.Count;
        }

        /// <summary>Nhãn nhỏ gối lên mép trên của ô, để không che chữ mô tả.</summary>
        void DrawComboTag(Transform tile, PartDef part, float width)
        {
            if (!CompletesCombo(part)) return;
            var tag = Ui.Panel("Tag", tile, width - 58, -8, 54, 18, Ui.Warning);
            tag.raycastTarget = false;
            Ui.Label(tag.transform, "Combo", 0, 0, 54, 18, 13, Ui.Ink, style: FontStyle.Bold);
        }

        static string AbilityTitle(AbilityDef ability, int level) => level > 1 ? $"{ability.Name} {level}" : ability.Name;

        void DrawEncounterTitle(Encounter encounter)
        {
            var kind = encounter.IsFinal ? "Trận cuối" : encounter.IsBoss ? "Trùm" : encounter.IsHard ? "Trận khó" : "Địch";
            Ui.Label(root, $"{kind}: {encounter.Name}", 1470, 2, 440, 44, 26, encounter.IsBoss || encounter.IsHard ? Ui.Warning : Ui.Light);
        }

        string EncounterHint(Encounter encounter)
        {
            if (encounter.IsBoss) return $"{encounter.Boss.Story}. {encounter.Boss.Note}.";
            var hint = "Có thể rơi: " + string.Join(", ", run.DropsOf(encounter).Select(p => p.Name));
            return encounter.IsHard ? hint + ", và một lọ gen" : hint;
        }

        void DrawSquadSlot(int index)
        {
            float x = PlayerX(index), y = PlayerY(index), width = CardView.Width * fieldScale, height = CardView.Height * fieldScale;
            if (index == selected) Ui.Panel("Selected", root, x - 4, y - 4, width + 8, height + 8, Ui.Thread);

            var build = squad[index];
            // Ô bị con Hai thân chiếm thì bấm hay thả vào là chọn con đó.
            bool blocked = run.IsBlocked(index);
            int target = blocked ? (index + Battle.RowSize) % Battle.SlotCount : index;
            GameObject card;
            if (build.IsEmpty)
            {
                var empty = Ui.Panel("Empty", root, x, y, width, height, Ui.EmptySlot);
                Ui.Label(empty.transform, blocked ? $"Bị thân của\n{squad[target].Name}\nchiếm chỗ" : run.HasRoom ? "Ô trống\nbấm để khâu" : $"Bầy chỉ được\n{run.Body.MaxZombies} con", 0, 0, width, height, 18, Ui.Light);
                card = empty.gameObject;
                Feel.Tile(empty);
            }
            else
            {
                card = CardView.Create(root, x, y, build, run.Abilities, index, fieldScale).gameObject;
                var feel = Feel.Card(card.transform);
                if (changedZombie && index == selected) feel.Pop();
                if (run.HeartSlot == index) Ui.Label(card.transform, "Nhịp\nđập", 8, 40, 56, 44, 17, Ui.Thread, style: FontStyle.Bold);
            }

            var source = card.AddComponent<DragSource>();
            source.Payload = build.IsEmpty ? null : (object)index;
            source.GhostText = build.Name;
            source.GhostColor = Ui.Paper;
            source.Clicked = () => { selected = target; ShowSewing(); };

            var zone = card.AddComponent<DropZone>();
            zone.Accepts = payload => payload is int from ? from != index : payload is Piece p && squad[target].BestSlotFor(p.Part) != null;
            zone.Dropped = payload =>
            {
                if (payload is int from) SwapSquad(from, index);
                else if (payload is Piece piece) { selected = target; SewAnywhere(piece); }
            };
        }

        void SwapSquad(int from, int to)
        {
            run.Swap(from, to);
            selected = to;
            changedZombie = true;
            ShowSewing();
        }

        void DrawEnemies()
        {
            var enemies = run.Encounter.Slots;
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null) continue;
                var card = CardView.Create(root, SlotCenter(true, i), enemy, FaceOf(run.Encounter, i), run.Encounter.MaxHpOf(enemy), run.Encounter.BonusDamage, fieldScale);
                card.gameObject.AddComponent<DragSource>().Clicked = () => hintLine.text = EnemyHint(enemy, run.Encounter);
                card.gameObject.AddComponent<HoverTip>().Text = EnemyHint(enemy, run.Encounter);
                Feel.Card(card);
            }
        }

        static string EnemyHint(EnemyDef enemy, Encounter encounter)
        {
            var text = $"{enemy.Name}: {enemy.CardText(encounter.BonusDamage).ToLowerInvariant()}.";
            if (enemy.Breaks != null)
                text += enemy.Breaks == PartKind.Gene
                    ? " Trúng đòn là tắt 1 Gen tới hết trận."
                    : $" Trúng đòn là {TextUtil.NameOf(enemy.Breaks.Value)} mất {Battle.MutantWear} độ bền, về 0 thì hỏng.";
            return enemy.Note == "" ? text : $"{text} {enemy.Note}.";
        }

        void DrawBigCard()
        {
            var build = squad[selected];
            var card = Ui.Panel("BigCard", root, CenterX + 190, FieldTop, 620, 530, Ui.Paper).Page().transform;

            Ui.Label(card, build.IsEmpty ? "Khâu zombie mới" : build.Name, 10, 8, 600, 36, 26, Ui.Ink, style: FontStyle.Bold);
            DrawThreads(card, build);
            foreach (var slot in BigCardSlots)
                if (build.IsOpen(slot)) DrawSewSlot(card, slot);

            previewHp = Ui.Label(card, "", 10, 408, 600, 30, 24, Ui.Thread, style: FontStyle.Bold);
            previewSentence = Ui.Label(card, "", 24, 438, 572, 84, 19, Ui.Ink, TextAnchor.UpperCenter).Shrink(12);
            ShowPreview(build, false);

            var fight = Ui.Button(root, "Vào trận", CenterX + 360, FieldTop + 552, 280, 64, StartBattle, size: 30);
            var problem = run.FightProblem;
            fight.interactable = problem == null;
            bool hidesPart = HiddenParts.HiddenIn(run.Encounter) is HiddenPart part && !profile.Has(part);
            Ui.Label(root, problem ?? (hidesPart
                    ? "Một sợi chỉ đỏ đứt vương ở đây: trận này còn giấu một phần cơ thể của bạn."
                    : "Kéo bộ phận từ kho vào lá bài. Bấm vào mảnh trên lá bài để tháo."),
                CenterX, FieldTop + 618, CenterWidth, 26, 18, problem != null ? Ui.Paper : hidesPart ? Ui.Warning : Ui.Muted);
            DrawPowers(build);
        }

        /// <summary>Nút của các năng lực gốc dùng ở bàn khâu.</summary>
        void DrawPowers(ZombieBuild build)
        {
            const float y = FieldTop + 552;
            if (run.CanEvade)
                Ui.Button(root, "Lách đi: đổi đội hình địch", CenterX, y, 340, 64, () => { run.Evade(); ShowSewing(); }, Ui.EmptySlot, 20);
            if (!run.HasPower(HiddenPart.Heart)) return;
            bool chosen = run.HeartSlot == selected;
            Ui.Button(root, chosen ? "Nhịp đập: đang ở con này" : "Nhịp đập: chọn con này", CenterX + 660, y, 340, 64,
                () => { run.SetHeart(selected); ShowSewing(); }, Ui.EmptySlot, 20).interactable = build.IsComplete && !chosen;
        }

        const float ThreadStep = 0.04f;

        static Rect SlotRect(SewSlot slot, ZombieBuild build)
        {
            bool twoHeads = build.IsOpen(SewSlot.Head2), twoTorsos = build.IsOpen(SewSlot.Torso2);
            switch (slot)
            {
                case SewSlot.Brain: return new Rect(12, 46, 130, 90);
                case SewSlot.Gene1: return new Rect(16, 334, 160, 64);
                case SewSlot.Gene2: return new Rect(444, 334, 160, 64);
                case SewSlot.Head: return twoHeads ? new Rect(158, 46, 148, 90) : new Rect(195, 46, 230, 90);
                case SewSlot.Head2: return new Rect(314, 46, 148, 90);
                case SewSlot.Brain2: return new Rect(478, 46, 130, 90);
                case SewSlot.Torso: return twoTorsos ? new Rect(200, 166, 108, 112) : new Rect(240, 166, 140, 112);
                case SewSlot.Torso2: return new Rect(312, 166, 108, 112);
                case SewSlot.Arm: return new Rect(434, 164, 172, 116);
                case SewSlot.Arm2: return new Rect(14, 164, 172, 116);
                default: return new Rect(195, 308, 230, 90);
            }
        }

        /// <summary>Chỉ đỏ đứt nét từ Thân tới các phần đã gắn, và từ Não tới Đầu.</summary>
        void DrawThreads(Transform card, ZombieBuild build)
        {
            var torso = SlotRect(SewSlot.Torso, build);
            foreach (var slot in BigCardSlots)
            {
                if (build[slot] == null) continue;
                var r = SlotRect(slot, build);
                // Vừa khâu Thân thì mọi sợi chỉ chạy lại, vừa khâu phần khác thì chỉ sợi của nó.
                float stagger = justSewn && (slot == changedSlot || ZombieBuild.KindOf(changedSlot.Value) == PartKind.Torso) ? ThreadStep : 0;
                switch (ZombieBuild.KindOf(slot))
                {
                    case PartKind.Head: Ui.Dashes(card, new Vector2(r.center.x, r.yMax), new Vector2(Mathf.Clamp(r.center.x, 290, 330), torso.y), stagger); break;
                    case PartKind.Leg: Ui.Dashes(card, new Vector2(r.center.x, torso.yMax), new Vector2(r.center.x, r.y), stagger); break;
                    case PartKind.Arm:
                        bool left = slot == SewSlot.Arm2;
                        var last = build.IsOpen(SewSlot.Torso2) ? SlotRect(SewSlot.Torso2, build) : torso;
                        Ui.Dashes(card, new Vector2(left ? r.xMax : last.xMax, r.y + 42), new Vector2(left ? torso.x : r.x, r.y + 42), stagger);
                        if (!left && !build.IsOpen(SewSlot.Arm2)) DrawOtherArm(card, build, torso.x, stagger);
                        break;
                    case PartKind.Brain:
                        var head = SlotRect(slot == SewSlot.Brain ? SewSlot.Head : SewSlot.Head2, build);
                        if (slot == SewSlot.Brain) Ui.Dashes(card, new Vector2(r.xMax, r.center.y), new Vector2(head.x, r.center.y), stagger);
                        else Ui.Dashes(card, new Vector2(build.IsOpen(SewSlot.Head2) ? head.xMax : SlotRect(SewSlot.Head, build).xMax, r.center.y), new Vector2(r.x, r.center.y), stagger);
                        break;
                }
            }
        }

        /// <summary>Một Tay là một cặp, nên bên kia vẽ cánh tay còn lại. Chỉ là hình, muốn tháo thì bấm vào ô Tay.</summary>
        static void DrawOtherArm(Transform card, ZombieBuild build, float torsoX, float stagger)
        {
            var picture = Art.Of(build[SewSlot.Arm]);
            if (picture == null) return;
            var image = Art.Picture(card, picture, 112, 166, 60, 112);
            if (build.IsBroken(SewSlot.Arm)) image.color = BrokenPicture;
            Ui.Dashes(card, new Vector2(172, 206), new Vector2(torsoX, 206), stagger);
        }

        static readonly Color BrokenPicture = new Color(0.25f, 0.22f, 0.22f, 0.8f);

        void DrawSewSlot(Transform card, SewSlot slot)
        {
            var build = squad[selected];
            var part = build[slot];
            var r = SlotRect(slot, build);
            var image = Ui.Panel("Slot " + slot, card, r.x, r.y, r.width, r.height, SlotColor(slot));
            slotImages[slot] = image;

            bool required = slot == SewSlot.Head || slot == SewSlot.Torso || slot == SewSlot.Arm;
            if (part == null)
            {
                var hint = ZombieBuild.SlotName(slot) + (required ? "\n(bắt buộc)" : "\n(để trống được)");
                Ui.Label(image.transform, hint, 0, 0, r.width, r.height, 16, Ui.Light);
            }
            else
            {
                DrawSewnPart(image.transform, part, r.width, r.height, build.IsWorn(slot) ? 24 : 0, slot == SewSlot.Arm, build.IsBroken(slot));
                DrawDurability(image.transform, slot, r.width, r.height);
            }

            var click = image.gameObject.AddComponent<DragSource>();
            click.Clicked = () => Unsew(slot);

            var zone = image.gameObject.AddComponent<DropZone>();
            zone.Dropped = payload => { if (payload is Piece p) SewInto(slot, p); };
            zone.HoverStart = payload =>
            {
                if (!(payload is Piece p) || !run.CanSew(selected, slot, p.Part)) return;
                var preview = build.Clone();
                preview.Sew(slot, p);
                ShowPreview(preview, true);
            };
            zone.HoverEnd = () => ShowPreview(build, false);
            zone.Accepts = payload => payload is Piece p && run.CanSew(selected, slot, p.Part);
            var feel = Feel.Tile(image);
            feel.OnlyDrops = part == null;
            if (slot == changedSlot) feel.Pop();
        }

        /// <summary>Độ bền là các mũi chỉ ở góc dưới, mất mũi nào thì mũi đó mờ đi. Mòn thì có nút vá.</summary>
        void DrawDurability(Transform tile, SewSlot slot, float width, float height)
        {
            var build = squad[selected];
            for (int i = 0; i < build[slot].Durability; i++)
                Ui.Panel("Durability", tile, 6 + i * 8, height - 16, 4, 12, i < build.DurabilityOf(slot) ? Ui.Thread : new Color(0, 0, 0, 0.25f)).raycastTarget = false;
            if (!build.IsWorn(slot)) return;
            var button = Ui.Button(tile, run.FreeRepairs > 0 ? "Vá miễn phí" : $"Vá {RunRules.RepairPrice} Thịt", width - 96, height - 24, 92, 22,
                () => { run.Repair(selected, slot); changedSlot = slot; ShowSewing(); }, size: 14);
            button.name = "Repair " + slot;
            button.interactable = run.CanRepair(selected, slot);
        }

        /// <summary>Một bộ phận trên lá bài lớn: hình bên trái, chữ bên phải. Ô hẹp và ô Thân thì tên nằm trên cùng.</summary>
        static void DrawSewnPart(Transform tile, PartDef part, float width, float height, float footer, bool flip, bool broken)
        {
            var picture = Art.Of(part);
            if (part.Kind == PartKind.Torso)
            {
                // Thân nằm giữa để chỉ từ bốn phía nối vào.
                Ui.Label(tile, part.Name, 2, 0, width - 16, 20, 17, Ui.Ink, style: FontStyle.Bold).Shrink(10);
                if (picture != null) Art.Picture(tile, picture, 0, 20, width, 60);
                Ui.Label(tile, part.Description, 2, 80, width - 4, 32, 14, Ui.Ink).Shrink(9);
                return;
            }
            bool narrow = width < 140;
            float top = narrow ? 24 : 0;
            float pictureWidth = picture == null ? 0 : part.Kind == PartKind.Arm ? 46 : part.Kind == PartKind.Gene || narrow ? 46 : Mathf.Min(82, width * 0.46f);
            float textX = pictureWidth + 6, textWidth = width - textX - 6;
            if (picture != null)
            {
                var image = Art.Picture(tile, picture, 4, top + 2, pictureWidth, height - top - 4, flip);
                if (broken) image.color = BrokenPicture;
            }
            if (narrow) Ui.Label(tile, part.Name, 2, 2, width - 14, 22, 17, Ui.Ink, style: FontStyle.Bold).Shrink(12);
            else Ui.Label(tile, part.Name, textX, 2, textWidth - 8, 26, 19, Ui.Ink, style: FontStyle.Bold).Shrink(13);
            float textY = narrow ? 24 : 28;
            Ui.Label(tile, part.Kind == PartKind.Gene ? "bấm để tháo" : part.Description, textX, textY, textWidth, height - textY - 4 - footer, 15, Ui.Ink).Shrink(10);
        }

        /// <summary>Ô đã gắn chỉ hơi sẫm hơn giấy để hình nổi lên, ô trống thì tối hẳn.</summary>
        Color SlotColor(SewSlot slot)
        {
            if (squad[selected][slot] == null) return new Color(Ui.EmptySlot.r, Ui.EmptySlot.g, Ui.EmptySlot.b, 0.85f);
            return squad[selected].IsBroken(slot) ? new Color(0.2f, 0.12f, 0.1f, 0.4f) : new Color(0.25f, 0.15f, 0.05f, 0.1f);
        }

        void ShowPreview(ZombieBuild build, bool isPreview)
        {
            previewHp.text = $"Máu {run.Abilities.MaxHpOf(build, selected)}";
            previewHp.color = isPreview ? Ui.Good : Ui.Thread;
            previewSentence.text = build.SentenceWith(run.Abilities);
        }

        void HighlightSlots(PartDef part)
        {
            foreach (var pair in slotImages)
            {
                bool fits = part != null && run.CanSew(selected, pair.Key, part);
                pair.Value.Paint(fits ? Ui.Good : SlotColor(pair.Key));
                // Ô không nhận mảnh này thì mờ đi, cả hình lẫn chữ.
                if (!pair.Value.TryGetComponent<CanvasGroup>(out var group)) group = pair.Value.gameObject.AddComponent<CanvasGroup>();
                group.alpha = part == null || fits ? 1 : 0.45f;
            }
        }

        void DrawStash()
        {
            const float top = 864, gap = 8;
            const int perRow = 11, rows = 2, smallPerRow = 16;
            Ui.Panel("Stash", root, 10, top, 1900, 212, Ui.PanelColor);

            var owned = run.Stash;
            if (owned.Count == 0)
                Ui.Label(root, "Kho trống. Mua ở cửa hàng, hoặc bấm vào mảnh trên lá bài để tháo ra.", 24, top, 1870, 212, 20, Ui.Muted);
            // Nhiều loại quá thì thu nhỏ ô lại, chỉ còn tên và hình.
            bool small = owned.Count > perRow * rows;
            int columns = small ? smallPerRow : perRow;
            float width = small ? 110 : TileWidth;
            float height = small ? 196f / Mathf.Max(3, Mathf.CeilToInt(owned.Count / (float)smallPerRow)) - gap : TileHeight;
            var mergeShown = new HashSet<PartDef>();
            for (int i = 0; i < owned.Count; i++)
                DrawStashTile(owned[i], 20 + i % columns * (width + gap), top + 8 + i / columns * (height + gap), width, height,
                    small, run.CanMerge(owned[i].Part) && mergeShown.Add(owned[i].Part));
        }

        void DrawShop()
        {
            const float top = 736, y = top + 8;
            Ui.Panel("Shop", root, 10, top, 1900, 120, Ui.ShopColor);
            Ui.Label(root, "Cửa hàng", 24, y, 150, 50, 24, Ui.Light, TextAnchor.MiddleLeft, FontStyle.Bold);
            Ui.Label(root, "Thịt thừa không\ngiữ sang trận sau", 24, y + 48, 160, 48, 15, Ui.Muted, TextAnchor.MiddleLeft);

            for (int i = 0; i < run.Shop.Count; i++)
            {
                int index = i;
                var part = run.Shop[i];
                float x = 200 + i * 218;
                if (part == null)
                {
                    var sold = Ui.Panel("Sold", root, x, y, 210, 104, Ui.EmptySlot);
                    Ui.Label(sold.transform, "Đã mua", 0, 0, 210, 104, 18, Ui.Muted);
                    continue;
                }
                var tile = DrawPartTile("Shop " + i, root, part, $"{part.Name}: {RunRules.PriceOf(part)} Thịt", x, y, 210, 104, run.CanBuy(i));
                if (!run.CanBuy(i)) continue;
                Feel.Tile(tile);
                tile.gameObject.AddComponent<DragSource>().Clicked = () =>
                {
                    run.Buy(index);
                    Sounds.Play(Sound.Buy);
                    Feel.Burst(tile, root.parent);
                    changedPart = part;
                    ShowSewing();
                };
            }

            Ui.Button(root, $"Zombie cơ bản\n{RunRules.BasicZombiePrice} Thịt", 1310, y, 186, 104, () =>
            {
                int index = run.BuyZombie();
                if (index >= 0) { selected = index; changedZombie = true; }
                ShowSewing();
            }, size: 20).interactable = run.CanBuyZombie;
            Ui.Button(root, $"Đổi hàng\n{RunRules.RerollPrice} Thịt", 1506, y, 186, 104, () => { run.Reroll(); ShowSewing(); }, Ui.EmptySlot, 20)
                .interactable = run.CanReroll;

            var sell = Ui.Panel("Sell", root, 1702, y, 186, 104, Ui.EmptySlot);
            Ui.Label(sell.transform, "Bán lại", 4, 6, 178, 34, 20, Ui.Light, style: FontStyle.Bold);
            Ui.Label(sell.transform, $"Kéo đồ trong kho\nvào đây: {RunRules.SellPrice} Thịt", 4, 40, 178, 56, 16, Ui.Light);
            var zone = sell.gameObject.AddComponent<DropZone>();
            zone.Accepts = payload => payload is Piece piece && run.CanSell(piece);
            zone.Dropped = payload =>
            {
                if (!(payload is Piece piece)) return;
                if (run.Sell(piece))
                {
                    Sounds.Play(Sound.Buy);
                    ShowSewing();
                }
                else if (piece.Part.Kind == PartKind.Gene) hintLine.text = "Gen không bán được.";
                else if (piece.IsWorn && piece.Durability == 0) hintLine.text = "Bộ phận đã hỏng thì không bán được.";
            };
            Feel.Tile(sell).OnlyDrops = true;
        }

        Image DrawPartTile(string name, Transform parent, PartDef part, string title, float x, float y, float width, float height, bool enabled, float footer = 0)
        {
            float body = height - 34 - footer;
            var color = Ui.ColorOf(part.Kind);
            if (!enabled) color = Ui.Dim(color);
            var tile = Ui.Panel(name, parent, x, y, width, height, color).Scrap();
            Ui.Label(tile.transform, title, 8, 6, width - 26, 24, 17, Ui.Ink, style: FontStyle.Bold).Shrink(11);
            var picture = Art.Of(part);
            float pictureSize = picture == null ? 0 : Mathf.Min(body, width * 0.34f);
            if (picture != null)
                Art.Picture(tile.transform, picture, 4, 30 + (body - pictureSize) / 2, pictureSize, pictureSize).color = new Color(1, 1, 1, enabled ? 1 : 0.5f);
            Ui.Label(tile.transform, part.Description, pictureSize + 8, 30, width - pictureSize - 20, body - 4, 14, Ui.Ink).Shrink(9);
            DrawComboTag(tile.transform, part, width);
            return tile;
        }

        void DrawStashTile(Piece piece, float x, float y, float width, float height, bool small, bool canMerge)
        {
            var part = piece.Part;
            var title = $"{part.Name}  x{run.CountOf(piece)}" + (piece.IsWorn ? $" ({piece.Durability}/{part.Durability})" : "");
            Image tile;
            if (small)
            {
                tile = Ui.Panel("Part " + part.Name, root, x, y, width, height, Ui.ColorOf(part.Kind)).Scrap();
                Ui.Label(tile.transform, title, 2, 1, width - 14, 20, 13, Ui.Ink, style: FontStyle.Bold).Shrink(9);
                if (Art.Of(part) != null) Art.Picture(tile.transform, Art.Of(part), 4, 20, width - 60, height - 24);
                DrawComboTag(tile.transform, part, width);
            }
            else tile = DrawPartTile("Part " + part.Name, root, part, title, x, y, width, height, true, canMerge ? 26 : 0);
            if (canMerge)
            {
                Ui.Button(tile.transform, small ? "Ghép" : "Ghép 3 thành cấp 2", small ? width - 52 : 4, height - 26, small ? 48 : width - 8, 23,
                    () => { run.Merge(part); changedPart = part.Upgraded; ShowSewing(); }, size: 13).name = "Merge " + part.Name;
            }

            var source = tile.gameObject.AddComponent<DragSource>();
            source.Payload = piece;
            source.GhostText = part.Name;
            source.GhostColor = Ui.ColorOf(part.Kind);
            source.GhostPicture = Art.Of(part);
            source.Began = _ => HighlightSlots(part);
            source.Ended = () => HighlightSlots(null);
            source.Clicked = () => SewAnywhere(piece);
            var feel = Feel.Tile(tile);
            if (part == changedPart) feel.Pop();
        }

        void SewAnywhere(Piece piece)
        {
            var slot = squad[selected].BestSlotFor(piece.Part);
            if (slot.HasValue) SewInto(slot.Value, piece);
            else ShowSewing();
        }

        void SewInto(SewSlot slot, Piece piece)
        {
            int combos = squad[selected].Combos.Count;
            if (run.Sew(selected, slot, piece))
            {
                Sounds.Play(squad[selected].Combos.Count > combos ? Sound.Combo : Sound.Sew);
                changedSlot = slot;
                changedZombie = justSewn = true;
                ShowSewing();
            }
            else if (piece.Part.Gene == GeneEffect.TwoTorsos) hintLine.text = "Hai thân cần cả ô trước và ô sau. Hãy dời con đứng cùng cột với nó đi trước.";
        }

        void Unsew(SewSlot slot)
        {
            if (squad[selected][slot] != null) Sounds.Play(Sound.Rip);
            changedPart = squad[selected][slot];
            run.Unsew(selected, slot);
            ShowSewing();
        }

        // ---------- Nhặt bộ phận và kết thúc run ----------

        void ShowLoot()
        {
            Ui.Clear(root);
            DrawCorner(20);
            Ui.Label(root, "Nhặt bộ phận", 0, 70, ScreenWidth, 70, 48, Ui.Light, style: FontStyle.Bold);
            DrawLootRow(run.LootParts, $"Chọn thêm {run.PartPicksLeft} bộ phận", run.PartPicksLeft > 0, 190);
            if (lastEncounter.GivesGene) DrawLootRow(run.LootGenes, $"Chọn {run.GenePicksLeft} lọ gen", run.GenePicksLeft > 0, 520);
            Ui.Button(root, "Bỏ qua", ScreenWidth / 2 - 130, 880, 260, 60, () => { run.SkipLoot(); ShowNext(); }, Ui.EmptySlot);
        }

        void DrawLootRow(IReadOnlyList<PartDef> parts, string title, bool open, float y)
        {
            const float width = 340, height = 190, gap = 30;
            Ui.Label(root, open ? title : "Đã chọn xong", 0, y, ScreenWidth, 40, 26, Ui.Paper);
            float x = (ScreenWidth - parts.Count * width - (parts.Count - 1) * gap) / 2;
            foreach (var part in parts)
            {
                var tile = Ui.Panel("Loot " + part.Name, root, x, y + 60, width, height,
                    open ? Ui.ColorOf(part.Kind) : Color.Lerp(Ui.ColorOf(part.Kind), Ui.PanelColor, 0.7f)).Scrap();
                var picture = Art.Of(part);
                float textX = picture == null ? 16 : 140;
                if (picture != null) Art.Picture(tile.transform, picture, 12, 30, 124, 130);
                Ui.Label(tile.transform, part.Name, textX, 16, width - textX - 8, 40, 28, Ui.Ink, style: FontStyle.Bold);
                Ui.Label(tile.transform, part.Description, textX, 58, width - textX - 10, 92, 18, Ui.Ink).Shrink(12);
                Ui.Label(tile.transform, $"Đang có {OwnedCount(part)}" + (ComboCatalog.Of(part) is ComboDef combo ? $", combo {combo.Name}" : ""), textX, 152, width - textX - 8, 28, 16, Ui.Ink).Shrink(11);
                if (open)
                {
                    Feel.Tile(tile);
                    tile.gameObject.AddComponent<DragSource>().Clicked = () => { run.TakeLoot(part); Sounds.Play(Sound.Buy); Feel.Burst(tile, root.parent); ShowNext(); };
                }
                x += width + gap;
            }
        }

        void ShowAbilityChoice()
        {
            const float width = 420, height = 440, gap = 40;
            Ui.Clear(root);
            DrawCorner(20);
            Ui.Label(root, "Chọn một khả năng", 0, 90, ScreenWidth, 70, 48, Ui.Light, style: FontStyle.Bold);
            Ui.Label(root, "Có tác dụng cho cả bầy đến hết run", 0, 165, ScreenWidth, 36, 22, Ui.Muted);

            var options = run.AbilityOptions;
            float x = (ScreenWidth - options.Count * width - (options.Count - 1) * gap) / 2;
            foreach (var ability in options)
            {
                var card = Ui.Panel("Choose " + ability.Name, root, x, 250, width, height, Ui.ColorOf(ability.Tier)).Page();
                card.Paint(Ui.ColorOf(ability.Tier));
                int level = run.Abilities.LevelOf(ability) + 1;
                Ui.Label(card.transform, Ui.NameOf(ability.Tier) + (level > 1 ? ", nâng lên cấp 2" : ""), 0, 20, width, 30, 20, Ui.Ink);
                Ui.Label(card.transform, AbilityTitle(ability, level), 10, 60, width - 20, 60, 40, Ui.Ink, style: FontStyle.Bold);
                Ui.Label(card.transform, ability.DescriptionAt(level), 30, 140, width - 60, 130, 26, Ui.Ink);
                if (ability.EvolvesWith != null)
                    Ui.Label(card.transform, $"Cấp 2 và có {ability.EvolvesWith.Name} thì tiến hóa thành {ability.EvolvedName}", 30, 268, width - 60, 60, 19, Ui.Thread, style: FontStyle.Bold);
                Ui.Label(card.transform, WhoBenefits(ability), 30, 336, width - 60, 84, 19, Ui.Ink).Shrink(13);
                Feel.Sheet(card);
                card.gameObject.AddComponent<DragSource>().Clicked = () => { run.TakeAbility(ability); Sounds.Play(Sound.Ability); Feel.Burst(card, root.parent); ShowNext(); };
                x += width + gap;
            }

            Ui.Button(root, $"Đổi thẻ (còn {run.AbilityRerollsLeft})", 600, 760, 340, 70, () => { run.RerollAbilities(); ShowNext(); }, Ui.EmptySlot)
                .interactable = run.CanRerollAbilities;
            Ui.Button(root, $"Bỏ qua, thêm {RunRules.SkipAbilityMeat} Thịt", 980, 760, 340, 70, () => { run.SkipAbility(); ShowNext(); }, Ui.EmptySlot);
        }

        string WhoBenefits(AbilityDef ability)
        {
            var zombies = squad.Where(z => z.IsComplete).ToList();
            var helped = zombies.Where(ability.Helps).ToList();
            if (helped.Count == 0) return "Chưa con nào trong bầy được lợi";
            return helped.Count == zombies.Count ? "Hợp với: cả bầy" : "Hợp với: " + string.Join(", ", helped.Select(z => z.Name));
        }

        int OwnedCount(PartDef part) => run.CountOf(part) + squad.Sum(z => ZombieBuild.AllSlots.Count(s => z[s] == part));
    }
}
