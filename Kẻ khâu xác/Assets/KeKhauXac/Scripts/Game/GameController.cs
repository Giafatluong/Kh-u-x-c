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
        const float FieldTop = 76, RowHeight = CardView.Height + 10, ColumnWidth = CardView.Width + 12;
        const float CenterX = 460, CenterWidth = 1000;
        const float TileWidth = 163, TileHeight = 94;

        static readonly SewSlot[] BigCardSlots =
        {
            SewSlot.Brain, SewSlot.Gene1, SewSlot.Gene2, SewSlot.Head, SewSlot.Head2,
            SewSlot.Torso, SewSlot.Arm, SewSlot.Arm2, SewSlot.Leg, SewSlot.Torso2, SewSlot.Leg2, SewSlot.Brain2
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
            DrawFamilies();
            DrawShop();
            DrawStash();
            root.gameObject.SetActive(true);
        }

        /// <summary>Các khả năng đang có: xếp dọc cạnh lá bài lớn, hoặc xếp ngang trong trận.</summary>
        void DrawAbilities(Transform parent, float x, float y, bool horizontal)
        {
            const float width = 180, height = 100, gap = 8;
            abilityTiles.Clear();
            foreach (var ability in run.Abilities.Owned)
            {
                var tile = Ui.Panel("Ability " + ability.Name, parent, x, y, width, height, Ui.ColorOf(ability.Tier)).Scrap();
                tile.raycastTarget = false;
                abilityTiles[ability] = tile;
                Ui.Label(tile.transform, run.Abilities.NameOf(ability), 4, 4, width - 8, 26, 18, Ui.Ink, style: FontStyle.Bold).Shrink(12);
                Ui.Label(tile.transform, run.Abilities.Describe(ability), 6, 30, width - 12, height - 34, 14, Ui.Ink).Shrink(10);
                if (horizontal) x += width + gap;
                else y += height + gap;
            }
        }

        /// <summary>Bốn hệ bên phải lá bài lớn: đang có mấy bộ phận, đủ thì sáng lên. Màu trùng với chấm màu trên mảnh.</summary>
        void DrawFamilies()
        {
            const float width = 180, height = 100, gap = 8;
            float y = FieldTop;
            foreach (var family in Families.All)
            {
                int count = Families.Count(squad, family, run.Abilities);
                bool active = count >= Families.Needed;
                var tile = Ui.Panel("Family " + family, root, CenterX + 820, y, width, height, active ? Ui.Paper : Ui.EmptySlot);
                tile.raycastTarget = false;
                Ui.Panel("Dot", tile.transform, 8, 10, 14, 14, Ui.ColorOf(family)).raycastTarget = false;
                var ink = active ? Ui.Ink : Ui.Light;
                Ui.Label(tile.transform, $"{Families.NameOf(family)} {count}/{Families.Needed}", 24, 4, width - 28, 26, 17, ink, style: FontStyle.Bold);
                Ui.Label(tile.transform, Families.BonusOf(family), 6, 30, width - 12, height - 34, 14, active ? Ui.Ink : Ui.Muted);
                y += height + gap;
            }
        }

        static void DrawFamilyDot(Transform tile, PartDef part, float width)
        {
            if (part.Family != Family.None) Ui.Panel("Dot", tile, width - 14, 4, 10, 10, Ui.ColorOf(part.Family)).raycastTarget = false;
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

        void DrawColumnTitles()
        {
            Ui.Label(root, "Hàng sau", PlayerX(3), 46, CardView.Width, 20, 15, Ui.Muted);
            Ui.Label(root, "Hàng trước", PlayerX(0), 46, CardView.Width, 20, 15, Ui.Muted);
            Ui.Label(root, "Hàng trước", EnemyX(0), 46, CardView.Width, 20, 15, Ui.Muted);
            Ui.Label(root, "Hàng sau", EnemyX(3), 46, CardView.Width, 20, 15, Ui.Muted);
        }

        // Hàng trước của hai bên quay mặt vào giữa.
        static float PlayerX(int slot) => slot < Battle.RowSize ? 20 + ColumnWidth : 20;
        static float EnemyX(int slot) => slot < Battle.RowSize ? 1484 : 1484 + ColumnWidth;
        static float SlotY(int slot) => FieldTop + slot % Battle.RowSize * RowHeight;

        void DrawSquadSlot(int index)
        {
            float x = PlayerX(index), y = SlotY(index);
            if (index == selected)
                Ui.Panel("Selected", root, x - 4, y - 4, CardView.Width + 8, CardView.Height + 8, Ui.Thread);

            var build = squad[index];
            // Ô bị con Hai thân chiếm thì bấm hay thả vào là chọn con đó.
            bool blocked = run.IsBlocked(index);
            int target = blocked ? (index + Battle.RowSize) % Battle.SlotCount : index;
            GameObject card;
            if (build.IsEmpty)
            {
                var empty = Ui.Panel("Empty", root, x, y, CardView.Width, CardView.Height, Ui.EmptySlot);
                Ui.Label(empty.transform, blocked ? $"Bị thân của\n{squad[target].Name}\nchiếm chỗ" : run.HasRoom ? "Ô trống\nbấm để khâu" : $"Bầy chỉ được\n{run.Body.MaxZombies} con", 0, 0, CardView.Width, CardView.Height, 18, Ui.Muted);
                card = empty.gameObject;
            }
            else
            {
                card = CardView.Create(root, x, y, build, run.Abilities, index).gameObject;
                if (run.HeartSlot == index) Ui.Label(card.transform, "Nhịp\nđập", 4, 140, 56, 38, 14, Ui.Thread, style: FontStyle.Bold);
            }

            var source = card.AddComponent<DragSource>();
            source.Payload = build.IsEmpty ? null : (object)index;
            source.GhostText = build.Name;
            source.GhostColor = Ui.Paper;
            source.Clicked = () => { selected = target; ShowSewing(); };

            card.AddComponent<DropZone>().Dropped = payload =>
            {
                if (payload is int from) SwapSquad(from, index);
                else if (payload is Piece piece) { selected = target; SewAnywhere(piece); }
            };
        }

        void SwapSquad(int from, int to)
        {
            run.Swap(from, to);
            selected = to;
            ShowSewing();
        }

        void DrawEnemies()
        {
            var enemies = run.Encounter.Slots;
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null) continue;
                var card = CardView.Create(root, EnemyX(i), SlotY(i), enemy, run.Encounter.MaxHpOf(enemy));
                card.gameObject.AddComponent<DragSource>().Clicked = () => hintLine.text = EnemyHint(enemy);
            }
        }

        static string EnemyHint(EnemyDef enemy)
        {
            var text = $"{enemy.Name}: {enemy.CardText.ToLowerInvariant()}.";
            if (enemy.IsMutant)
                text += enemy.Breaks == PartKind.Gene
                    ? " Trúng đòn là tắt 1 Gen tới hết trận."
                    : $" Trúng đòn là {TextUtil.NameOf(enemy.Breaks.Value)} mất {Battle.MutantWear} độ bền, về 0 thì hỏng.";
            return enemy.Note == "" ? text : $"{text} {enemy.Note}.";
        }

        void DrawBigCard()
        {
            var build = squad[selected];
            var card = Ui.Panel("BigCard", root, CenterX + 190, FieldTop, 620, 530, Ui.Paper).ZombieCard().transform;

            Ui.Label(card, build.IsEmpty ? "Khâu zombie mới" : build.Name, 10, 8, 600, 36, 26, Ui.Ink, style: FontStyle.Bold);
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

        static Rect SlotRect(SewSlot slot, ZombieBuild build)
        {
            bool twoHeads = build.IsOpen(SewSlot.Head2), twoTorsos = build.IsOpen(SewSlot.Torso2), twoLegs = build.IsOpen(SewSlot.Leg2);
            switch (slot)
            {
                case SewSlot.Brain: return new Rect(16, 54, 130, 90);
                case SewSlot.Gene1: return new Rect(16, 322, 160, 60);
                case SewSlot.Gene2: return new Rect(444, 322, 160, 60);
                case SewSlot.Head: return twoHeads ? new Rect(156, 54, 150, 90) : new Rect(200, 54, 220, 90);
                case SewSlot.Head2: return new Rect(314, 54, 150, 90);
                case SewSlot.Brain2: return new Rect(474, 54, 130, 90);
                case SewSlot.Torso: return twoTorsos ? new Rect(215, 150, 190, 74) : new Rect(215, 156, 190, 140);
                case SewSlot.Torso2: return new Rect(215, 226, 190, 74);
                case SewSlot.Arm: return new Rect(417, 168, 180, 116);
                case SewSlot.Arm2: return new Rect(23, 168, 180, 116);
                case SewSlot.Leg2: return new Rect(313, 308, 121, 90);
                default: return twoLegs ? new Rect(186, 308, 121, 90) : new Rect(195, 308, 230, 90);
            }
        }

        void DrawSewSlot(Transform card, SewSlot slot)
        {
            var build = squad[selected];
            var part = build[slot];
            var r = SlotRect(slot, build);
            var image = Ui.Panel("Slot " + slot, card, r.x, r.y, r.width, r.height, SlotColor(slot)).Scrap();
            slotImages[slot] = image;

            bool required = slot == SewSlot.Head || slot == SewSlot.Torso || slot == SewSlot.Arm;
            if (part == null)
            {
                var hint = ZombieBuild.SlotName(slot) + (required ? "\n(bắt buộc)" : "\n(để trống được)");
                Ui.Label(image.transform, hint, 0, 0, r.width, r.height, 16, Ui.Light);
            }
            else
            {
                bool worn = build.IsWorn(slot);
                DrawSewnPart(image.transform, part, r.width, r.height - (worn ? 22 : 0), slot == SewSlot.Arm2);
                DrawFamilyDot(image.transform, part, r.width);
                DrawDurability(image.transform, slot, r.height);
                if (slot == SewSlot.Head || slot == SewSlot.Head2) Ui.Stitches(card, r.x + r.width / 2 - 30, 150, 60, false);
                if (slot == SewSlot.Leg || slot == SewSlot.Leg2) Ui.Stitches(card, r.x + r.width / 2 - 45, 302, 90, false);
                if (slot == SewSlot.Arm) Ui.Stitches(card, 411, r.y + 26, 64, true);
                if (slot == SewSlot.Arm2) Ui.Stitches(card, 209, r.y + 26, 64, true);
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
        }

        /// <summary>Độ bền là các mũi chỉ ở góc dưới, mất mũi nào thì mũi đó mờ đi. Mòn thì có nút vá.</summary>
        void DrawDurability(Transform tile, SewSlot slot, float height)
        {
            var build = squad[selected];
            for (int i = 0; i < build[slot].Durability; i++)
                Ui.Panel("Durability", tile, 6 + i * 8, height - 16, 4, 12, i < build.DurabilityOf(slot) ? Ui.Thread : new Color(0, 0, 0, 0.25f)).raycastTarget = false;
            if (!build.IsWorn(slot)) return;
            var button = Ui.Button(tile, run.FreeRepairs > 0 ? "Vá miễn phí" : $"Vá {RunRules.RepairPrice} Thịt", 34, height - 24, 92, 22,
                () => { run.Repair(selected, slot); ShowSewing(); }, size: 14);
            button.name = "Repair " + slot;
            button.interactable = run.CanRepair(selected, slot);
        }

        /// <summary>Một bộ phận trên lá bài lớn: hình bên trái, chữ bên phải. Thân thì hình nằm giữa.</summary>
        static void DrawSewnPart(Transform tile, PartDef part, float width, float height, bool leftArm)
        {
            var picture = Art.Of(part);
            bool flip = part.Kind == PartKind.Arm && leftArm != Art.FacesLeft(part);
            if (part.Kind == PartKind.Gene)
            {
                float textX = picture == null ? 2 : 46;
                if (picture != null) Art.Picture(tile, picture, 4, 4, 42, 52);
                Ui.Label(tile, part.Name, textX, 4, width - textX - 2, 28, 18, Ui.Ink, style: FontStyle.Bold).Shrink(12);
                Ui.Label(tile, "bấm để tháo", textX, 32, width - textX - 2, 22, 13, Ui.Ink).Shrink(10);
                return;
            }
            Ui.Label(tile, part.Name, 2, 2, width - 4, 26, 19, Ui.Ink, style: FontStyle.Bold);
            // Mảnh hẹp thì chừa chỗ cho các mũi chỉ độ bền ở góc dưới.
            if (picture == null)
                Ui.Label(tile, part.Description, 6, 28, width - 12, height - (width < 125 ? 46 : 32), 14, Ui.Ink).Shrink(9);
            else if (part.Kind == PartKind.Torso && height > 100)
            {
                Art.Picture(tile, picture, 4, 29, width - 8, height - 73);
                Ui.Label(tile, part.Description, 4, height - 44, width - 8, 40, 14, Ui.Ink).Shrink(10);
            }
            else
            {
                float size = part.Kind == PartKind.Arm ? 74 : Mathf.Min(height - 30, width * 0.4f);
                Art.Picture(tile, picture, 4, 26 + (height - 28 - size) / 2, size, size, flip);
                Ui.Label(tile, part.Description, size + 6, 28, width - size - 10, height - 32, 14, Ui.Ink).Shrink(10);
            }
        }

        Color SlotColor(SewSlot slot)
        {
            if (squad[selected][slot] == null) return Ui.EmptySlot;
            var color = Ui.ColorOf(ZombieBuild.KindOf(slot));
            return squad[selected].IsBroken(slot) ? Ui.Dim(color) : color;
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
                pair.Value.Paint(part != null && run.CanSew(selected, pair.Key, part) ? Ui.Good : SlotColor(pair.Key));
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
                if (run.CanBuy(i)) tile.gameObject.AddComponent<DragSource>().Clicked = () => { run.Buy(index); Sounds.Play(Sound.Buy); ShowSewing(); };
            }

            Ui.Button(root, $"Zombie cơ bản\n{RunRules.BasicZombiePrice} Thịt", 1310, y, 280, 104, () =>
            {
                int index = run.BuyZombie();
                if (index >= 0) selected = index;
                ShowSewing();
            }, size: 22).interactable = run.CanBuyZombie;
            Ui.Button(root, $"Đổi hàng\n{RunRules.RerollPrice} Thịt", 1610, y, 280, 104, () => { run.Reroll(); ShowSewing(); }, Ui.EmptySlot, 22)
                .interactable = run.CanReroll;
        }

        static Image DrawPartTile(string name, Transform parent, PartDef part, string title, float x, float y, float width, float height, bool enabled, float footer = 0)
        {
            float body = height - 34 - footer;
            var color = Ui.ColorOf(part.Kind);
            if (!enabled) color = Ui.Dim(color);
            var tile = Ui.Panel(name, parent, x, y, width, height, color).Scrap();
            Ui.Label(tile.transform, title, 4, 4, width - 18, 26, 17, Ui.Ink, style: FontStyle.Bold).Shrink(11);
            DrawFamilyDot(tile.transform, part, width);
            var picture = Art.Of(part);
            float pictureSize = picture == null ? 0 : Mathf.Min(body, width * 0.34f);
            if (picture != null)
                Art.Picture(tile.transform, picture, 4, 30 + (body - pictureSize) / 2, pictureSize, pictureSize).color = new Color(1, 1, 1, enabled ? 1 : 0.5f);
            Ui.Label(tile.transform, part.Description, pictureSize + 6, 30, width - pictureSize - 10, body, 14, Ui.Ink).Shrink(9);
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
                DrawFamilyDot(tile.transform, part, width);
                if (Art.Of(part) != null) Art.Picture(tile.transform, Art.Of(part), 4, 21, height - 23, height - 23);
            }
            else tile = DrawPartTile("Part " + part.Name, root, part, title, x, y, width, height, true, canMerge ? 26 : 0);
            if (canMerge)
            {
                Ui.Button(tile.transform, small ? "Ghép" : "Ghép 3 thành cấp 2", small ? width - 52 : 4, height - 26, small ? 48 : width - 8, 23,
                    () => { run.Merge(part); ShowSewing(); }, size: 13).name = "Merge " + part.Name;
            }

            var source = tile.gameObject.AddComponent<DragSource>();
            source.Payload = piece;
            source.GhostText = part.Name;
            source.GhostColor = Ui.ColorOf(part.Kind);
            source.GhostPicture = Art.Of(part);
            source.Began = _ => HighlightSlots(part);
            source.Ended = () => HighlightSlots(null);
            source.Clicked = () => SewAnywhere(piece);
        }

        void SewAnywhere(Piece piece)
        {
            var slot = squad[selected].BestSlotFor(piece.Part);
            if (slot.HasValue) SewInto(slot.Value, piece);
            else ShowSewing();
        }

        void SewInto(SewSlot slot, Piece piece)
        {
            if (run.Sew(selected, slot, piece))
            {
                Sounds.Play(Sound.Sew);
                ShowSewing();
            }
            else if (piece.Part.Gene == GeneEffect.TwoTorsos) hintLine.text = "Hai thân cần cả ô trước và ô sau. Hãy dời con đứng cùng cột với nó đi trước.";
        }

        void Unsew(SewSlot slot)
        {
            if (squad[selected][slot] != null) Sounds.Play(Sound.Rip);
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
                Ui.Label(tile.transform, $"Đang có {OwnedCount(part)}" + (part.Family == Family.None ? "" : $", hệ {Families.NameOf(part.Family)}"), textX, 152, width - textX - 8, 28, 16, Ui.Ink);
                if (open) tile.gameObject.AddComponent<DragSource>().Clicked = () => { run.TakeLoot(part); Sounds.Play(Sound.Buy); ShowNext(); };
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
                var card = Ui.Panel("Choose " + ability.Name, root, x, 250, width, height, Ui.ColorOf(ability.Tier)).Scrap();
                int level = run.Abilities.LevelOf(ability) + 1;
                Ui.Label(card.transform, Ui.NameOf(ability.Tier) + (level > 1 ? ", nâng lên cấp 2" : ""), 0, 20, width, 30, 20, Ui.Ink);
                Ui.Label(card.transform, AbilityTitle(ability, level), 10, 60, width - 20, 60, 40, Ui.Ink, style: FontStyle.Bold);
                Ui.Label(card.transform, ability.DescriptionAt(level), 30, 140, width - 60, 130, 26, Ui.Ink);
                if (ability.EvolvesWith != null)
                    Ui.Label(card.transform, $"Cấp 2 và có {ability.EvolvesWith.Name} thì tiến hóa thành {ability.EvolvedName}", 30, 268, width - 60, 60, 19, Ui.Thread, style: FontStyle.Bold);
                Ui.Label(card.transform, WhoBenefits(ability), 30, 336, width - 60, 84, 19, Ui.Ink).Shrink(13);
                card.gameObject.AddComponent<DragSource>().Clicked = () => { run.TakeAbility(ability); Sounds.Play(Sound.Ability); ShowNext(); };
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
