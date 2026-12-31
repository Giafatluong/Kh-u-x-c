using System;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>Dựng giao diện bằng code. Tọa độ tính từ góc trên bên trái của phần tử cha.</summary>
    static class Ui
    {
        public static readonly Color Background = new Color32(0x1f, 0x1b, 0x1a, 0xff);
        public static readonly Color PanelColor = new Color32(0x2c, 0x26, 0x24, 0xff);
        public static readonly Color Paper = new Color32(0xd9, 0xc9, 0xa3, 0xff);
        public static readonly Color EnemyPaper = new Color32(0xb4, 0xb9, 0xb8, 0xff);
        public static readonly Color Ink = new Color32(0x2a, 0x20, 0x1c, 0xff);
        public static readonly Color Light = new Color32(0xee, 0xe4, 0xcf, 0xff);
        public static readonly Color Muted = new Color32(0xa0, 0x94, 0x82, 0xff);
        public static readonly Color Thread = new Color32(0xb3, 0x26, 0x1e, 0xff);
        public static readonly Color Good = new Color32(0x5f, 0xa3, 0x4a, 0xff);
        public static readonly Color ShopColor = new Color32(0x3a, 0x2c, 0x22, 0xff);
        public static readonly Color Warning = new Color32(0xe0, 0x9a, 0x3e, 0xff);
        public static readonly Color EmptySlot = new Color32(0x40, 0x38, 0x34, 0xff);
        public static readonly Color ButtonColor = new Color32(0x6b, 0x2a, 0x25, 0xff);

        static Font font;

        static Font Font
        {
            get
            {
                if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Noto Sans" }, 24);
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Color ColorOf(PartKind kind)
        {
            switch (kind)
            {
                case PartKind.Head: return new Color32(0xc9, 0x8b, 0x5a, 0xff);
                case PartKind.Torso: return new Color32(0x8f, 0xa8, 0x6b, 0xff);
                case PartKind.Arm: return new Color32(0xc4, 0x6f, 0x62, 0xff);
                case PartKind.Leg: return new Color32(0x7e, 0x9d, 0xb5, 0xff);
                case PartKind.Brain: return new Color32(0xd8, 0xa0, 0xa8, 0xff);
                default: return new Color32(0xa2, 0x84, 0xb8, 0xff);
            }
        }

        /// <summary>Màu của mảnh đã hỏng hoặc chưa mua được.</summary>
        public static Color Dim(Color color) => Color.Lerp(color, PanelColor, 0.6f);

        public static Color ColorOf(AbilityTier tier)
        {
            switch (tier)
            {
                case AbilityTier.Common: return new Color32(0xb9, 0xb0, 0x9c, 0xff);
                case AbilityTier.Rare: return new Color32(0x6f, 0xa3, 0xc9, 0xff);
                default: return new Color32(0xc9, 0x8a, 0xd6, 0xff);
            }
        }

        public static string NameOf(AbilityTier tier) =>
            tier == AbilityTier.Common ? "Thường" : tier == AbilityTier.Rare ? "Hiếm" : "Sử thi";

        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            return rect;
        }

        public static Image Panel(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var label = Rect("Label", parent, x, y, w, h).gameObject.AddComponent<Text>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = anchor;
            label.raycastTarget = false;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        /// <summary>Chữ dài thì tự thu nhỏ cho vừa khung, không tràn ra ngoài.</summary>
        public static Text Shrink(this Text label, int minSize)
        {
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = minSize;
            label.resizeTextMaxSize = label.fontSize;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }

        public static Button Button(Transform parent, string text, float x, float y, float w, float h, Action onClick,
            Color? color = null, int size = 24)
        {
            var image = Panel("Button " + text, parent, x, y, w, h, color ?? ButtonColor);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.Click);
                onClick();
            });
            Label(image.transform, text, 0, 0, w, h, size, Light, style: FontStyle.Bold);
            Feel.Button(button);
            return button;
        }

        /// <summary>Một hàng mũi chỉ đỏ nối hai mảnh.</summary>
        public static void Stitches(Transform parent, float x, float y, float length, bool vertical)
        {
            var rect = vertical ? Rect("Stitches", parent, x - 6, y, 12, length) : Rect("Stitches", parent, x, y - 6, length, 12);
            var stitches = rect.gameObject.AddComponent<StitchLine>();
            stitches.Vertical = vertical;
            stitches.color = Thread;
            stitches.raycastTarget = false;
        }

        /// <summary>Sợi chỉ đỏ đứt nét nối hai bộ phận đặt rời nhau. Stagger lớn hơn 0 thì từng mũi hiện ra cách nhau bấy nhiêu giây.</summary>
        public static void Dashes(Transform parent, Vector2 from, Vector2 to, float stagger = 0)
        {
            const float dash = 12, step = 20, thickness = 4;
            var way = to - from;
            float angle = -Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            int count = Mathf.Max(1, Mathf.RoundToInt((way.magnitude + step - dash) / step));
            for (int i = 0; i < count; i++)
            {
                var center = from + way * ((i + 0.5f) / count);
                var piece = Panel("Stitches", parent, center.x - dash / 2, center.y - thickness / 2, dash, thickness, Thread);
                piece.raycastTarget = false;
                piece.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
                if (stagger > 0) piece.gameObject.AddComponent<AppearLater>().Delay = stagger * (i + 1);
            }
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }
    }

    /// <summary>Cả hàng mũi chỉ vẽ bằng một hình duy nhất, thay cho mỗi mũi một đối tượng.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class StitchLine : MaskableGraphic
    {
        const float Step = 12, Thickness = 3;

        public bool Vertical;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var area = rectTransform.rect;
            float length = Vertical ? area.height : area.width;
            for (float d = 0; d + Thickness <= length; d += Step)
            {
                if (Vertical) AddQuad(mesh, area.xMin, area.yMax - d - Thickness, area.xMax, area.yMax - d);
                else AddQuad(mesh, area.xMin + d, area.yMin, area.xMin + d + Thickness, area.yMax);
            }
        }

        void AddQuad(VertexHelper mesh, float left, float bottom, float right, float top)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), color, Vector2.zero);
            mesh.AddVert(new Vector3(left, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, top), color, Vector2.zero);
            mesh.AddVert(new Vector3(right, bottom), color, Vector2.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }

    /// <summary>Thứ có thể nhấc lên bằng chuột: một bộ phận trong kho hoặc một lá bài trong đội hình.</summary>
    sealed class DragSource : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public object Payload;
        public string GhostText;
        public Color GhostColor;
        public Sprite GhostPicture;
        public Action<DragSource> Began;
        public Action Ended;
        public Action Clicked;

        RectTransform ghost;

        public void OnBeginDrag(PointerEventData data)
        {
            if (Payload == null) return;
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            const float width = 250, height = 100;
            var image = Ui.Panel("Ghost", canvas.transform, 0, 0, width, height, GhostColor).Scrap();
            image.raycastTarget = false;
            float textX = GhostPicture == null ? 8 : 104;
            if (GhostPicture != null) Art.Picture(image.transform, GhostPicture, 6, 4, 96, 92);
            Ui.Label(image.transform, GhostText, textX, 0, width - textX - 10, height, 24, Ui.Ink, style: FontStyle.Bold).Shrink(14);
            image.gameObject.AddComponent<GhostSway>();
            ghost = image.rectTransform;
            // Treo dưới con trỏ, để không che ô đang nhắm tới, và đung đưa quanh chỗ đang cầm.
            ghost.pivot = new Vector2(0.08f, 0.95f);
            Move(data);
            Began?.Invoke(this);
        }

        public void OnDrag(PointerEventData data) => Move(data);

        public void OnEndDrag(PointerEventData data)
        {
            if (ghost == null) return;
            Destroy(ghost.gameObject);
            Ended?.Invoke();
        }

        /// <summary>Nhấc một mảnh lên rồi thả lại đúng chỗ cũ thì Unity vẫn báo là bấm, nên phải bỏ qua.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (ghost == null && data.button == PointerEventData.InputButton.Left) Clicked?.Invoke();
        }

        void OnDestroy()
        {
            if (ghost != null) Destroy(ghost.gameObject);
        }

        void Move(PointerEventData data)
        {
            if (ghost == null) return;
            var canvas = (RectTransform)ghost.parent;
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvas, data.position, data.pressEventCamera, out var world))
                ghost.position = world;
        }
    }

    /// <summary>Rê chuột vào lá bài địch thì hiện tờ giấy nhỏ ghi nó làm gì.</summary>
    sealed class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        const float Width = 400, Pad = 20;

        public string Text;
        RectTransform tip;

        public void OnPointerEnter(PointerEventData data)
        {
            if (data.dragging || tip != null) return;
            var card = (RectTransform)transform;
            var parent = card.parent;
            var paper = Ui.Panel("Tip", parent, 0, 0, Width, 100, Color.white);
            paper.raycastTarget = false;
            var label = Ui.Label(paper.transform, Text, Pad, Pad, Width - Pad * 2, 60, 20, Ui.Ink, TextAnchor.UpperLeft);
            float height = Mathf.Ceil(label.preferredHeight) + Pad * 2;
            tip = paper.rectTransform;
            tip.sizeDelta = new Vector2(Width, height);
            paper.Page();
            // Địch đứng bên phải màn hình nên giấy hiện ra bên trái lá bài.
            float side = (card.sizeDelta.x * card.localScale.x + Width) / 2 + 8;
            tip.anchoredPosition = card.anchoredPosition + new Vector2(-side, 0);
        }

        public void OnPointerExit(PointerEventData data) => Close();
        void OnDisable() => Close();

        void Close()
        {
            if (tip != null) Destroy(tip.gameObject);
            tip = null;
        }
    }

    sealed class DropZone : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<object> Dropped;
        /// <summary>Thả vào đây có được không. Chỉ để ô sáng lên, luật vẫn do Dropped xét.</summary>
        public Func<object, bool> Accepts;
        public Action<object> HoverStart;
        public Action HoverEnd;

        static object PayloadOf(PointerEventData data) =>
            data.pointerDrag != null && data.pointerDrag.TryGetComponent<DragSource>(out var source) ? source.Payload : null;

        public bool CanTake(PointerEventData data) => Accepts != null && PayloadOf(data) is object payload && Accepts(payload);

        public void OnDrop(PointerEventData data)
        {
            var payload = PayloadOf(data);
            if (payload != null) Dropped?.Invoke(payload);
        }

        public void OnPointerEnter(PointerEventData data)
        {
            var payload = data.dragging ? PayloadOf(data) : null;
            if (payload != null) HoverStart?.Invoke(payload);
        }

        public void OnPointerExit(PointerEventData data) => HoverEnd?.Invoke();
    }
}
