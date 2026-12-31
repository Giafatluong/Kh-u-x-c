using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Phản ứng khi rê, nhấn và khi vừa có chuyện xảy ra, dùng chung cho nút, ô bộ phận và lá bài.
    /// Chỉ đổi cỡ và độ nghiêng quanh tâm, không đổi vị trí, nên không đụng tới bố cục và không chặn thao tác.
    /// </summary>
    sealed class Feel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        enum Glow { Shine, Edge, Shadow }

        const float HoverTime = 0.1f, PressTime = 0.06f, PopTime = 0.15f;
        const float PressedScale = 0.95f, PopSize = 0.14f;

        static readonly Color ShineColor = new Color(1, 1, 1, 0.07f);
        static readonly Color SoftShadow = new Color(0, 0, 0, 0.45f), DeepShadow = new Color(0, 0, 0, 0.75f);

        /// <summary>Ô không có gì để bấm thì chỉ phản ứng khi có mảnh hợp đang được kéo tới.</summary>
        public bool OnlyDrops;

        Glow glow;
        float grow, tilt;
        Vector3 baseScale;
        Selectable selectable;
        Behaviour glowEffect;
        bool hovering, pressed;
        float hover, press, pop;

        // ---------- Gắn vào ----------

        static Feel Add(Component target, Glow glow, float grow, float tilt = 0)
        {
            var feel = target.gameObject.AddComponent<Feel>();
            feel.glow = glow;
            feel.grow = grow;
            feel.tilt = tilt;
            feel.baseScale = target.transform.localScale;
            feel.TryGetComponent(out feel.selectable);
            return feel;
        }

        public static Feel Button(Component target) => Add(target, Glow.Shine, 1.05f);
        /// <summary>Ô nhỏ: bộ phận, món bán, đồ nhặt.</summary>
        public static Feel Tile(Component target) => Add(target, Glow.Edge, 1.07f, 2);
        /// <summary>Tờ giấy lớn. Rộng nên phóng ít và không nghiêng, kẻo góc chạm món bên cạnh.</summary>
        public static Feel Sheet(Component target) => Add(target, Glow.Edge, 1.02f);
        public static Feel Card(Component target) => Add(target, Glow.Shadow, 1.04f);

        // ---------- Chuột ----------

        bool Reacts => selectable == null || selectable.IsInteractable();

        public void OnPointerEnter(PointerEventData data)
        {
            if (!Reacts || !(data.dragging ? TryGetComponent<DropZone>(out var zone) && zone.CanTake(data) : !OnlyDrops)) return;
            hovering = true;
            // Màn hình vừa dựng lại dưới con chuột đang đứng yên thì vào thẳng dáng đang rê, không nảy và không kêu lần nữa.
            if (data.delta.sqrMagnitude > 0) Sounds.PlayHover();
            else hover = 1;
        }

        public void OnPointerExit(PointerEventData data) => hovering = false;

        public void OnPointerDown(PointerEventData data)
        {
            if (Reacts && !OnlyDrops && data.button == PointerEventData.InputButton.Left) pressed = true;
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (!pressed) return;
            pressed = false;
            if (hovering) Pop();
        }

        void OnDisable()
        {
            hovering = pressed = false;
            hover = press = pop = 0;
            Apply();
        }

        // ---------- Chuyển động ----------

        /// <summary>Nảy một nhịp, để thấy chỗ vừa thay đổi.</summary>
        public void Pop() => pop = 1;

        void Update()
        {
            float hoverGoal = hovering && Reacts ? 1 : 0, pressGoal = pressed ? 1 : 0;
            if (hover == hoverGoal && press == pressGoal && pop == 0 && transform.localScale == ScaleNow) return;
            float delta = Mathf.Min(Time.deltaTime, 0.05f);
            hover = Mathf.MoveTowards(hover, hoverGoal, delta / HoverTime);
            press = Mathf.MoveTowards(press, pressGoal, delta / PressTime);
            pop = Mathf.MoveTowards(pop, 0, delta / PopTime);
            Apply();
        }

        Vector3 ScaleNow =>
            baseScale * (Mathf.Lerp(Mathf.Lerp(1, grow, Mathf.SmoothStep(0, 1, hover)), PressedScale, press) * (1 + PopSize * Mathf.Sin(pop * Mathf.PI)));

        void Apply()
        {
            transform.localScale = ScaleNow;
            if (tilt != 0) transform.localRotation = Quaternion.Euler(0, 0, tilt * hover);
            ShowGlow(hover > 0);
        }

        void ShowGlow(bool on)
        {
            if (glow == Glow.Shadow)
            {
                if (!TryGetComponent<Shadow>(out var shadow)) return;
                shadow.effectColor = Color.Lerp(SoftShadow, DeepShadow, hover);
                shadow.effectDistance = new Vector2(6, -6) * (1 + hover);
                return;
            }
            if (glowEffect == null)
            {
                if (!on) return;
                glowEffect = MakeGlow();
            }
            glowEffect.enabled = on;
        }

        Behaviour MakeGlow()
        {
            var size = ((RectTransform)transform).sizeDelta;
            if (glow == Glow.Shine)
            {
                var shine = Ui.Panel("Shine", transform, 0, 0, size.x, size.y, ShineColor);
                shine.raycastTarget = false;
                shine.transform.SetAsFirstSibling();
                return shine;
            }
            if (GetComponent<Image>().sprite != null)
            {
                // Viền chạy theo mép giấy rách.
                var outline = gameObject.AddComponent<Outline>();
                outline.effectColor = Ui.Warning;
                outline.effectDistance = new Vector2(3, 3);
                return outline;
            }
            var frame = Ui.Rect("Frame", transform, 0, 0, size.x, size.y).gameObject.AddComponent<Frame>();
            frame.color = Ui.Warning;
            frame.raycastTarget = false;
            return frame;
        }

        // ---------- Hiệu ứng không gắn với màn hình đang dựng ----------

        /// <summary>
        /// Bản sao của món vừa lấy phồng lên rồi tan. Nó nằm ngoài gốc giao diện, nên màn hình dựng lại ngay mà không phải chờ.
        /// </summary>
        public static void Burst(Component source, Transform canvas)
        {
            var copy = Instantiate(source.gameObject, canvas, true);
            copy.name = "Burst";
            foreach (var part in copy.GetComponentsInChildren<MonoBehaviour>())
                if (part is Feel || part is DragSource || part is DropZone) Destroy(part);
            copy.AddComponent<CanvasGroup>().blocksRaycasts = false;
            copy.AddComponent<BurstFade>();
        }
    }

    sealed class BurstFade : MonoBehaviour
    {
        const float Duration = 0.15f;

        Vector3 start;
        float time;

        void Start() => start = transform.localScale;

        void Update()
        {
            time += Time.deltaTime;
            transform.localScale = start * (1 + 0.2f * time / Duration);
            GetComponent<CanvasGroup>().alpha = 1 - time / Duration;
            if (time >= Duration) Destroy(gameObject);
        }
    }

    /// <summary>Hình đang kéo: phồng lên lúc nhấc và nghiêng theo hướng tay kéo.</summary>
    sealed class GhostSway : MonoBehaviour
    {
        const float MaxAngle = 14, AnglePerSpeed = 0.012f, GrowTime = 0.1f;

        float angle, grown, lastX;

        void Awake() => transform.localScale = Vector3.one * 0.8f;
        void Start() => lastX = transform.localPosition.x;

        void Update()
        {
            float delta = Mathf.Min(Time.deltaTime, 0.05f);
            if (delta <= 0) return;
            float speed = (transform.localPosition.x - lastX) / delta;
            lastX = transform.localPosition.x;
            angle = Mathf.Lerp(angle, Mathf.Clamp(-speed * AnglePerSpeed, -MaxAngle, MaxAngle), 1 - Mathf.Exp(-14 * delta));
            transform.localRotation = Quaternion.Euler(0, 0, angle);
            grown = Mathf.MoveTowards(grown, 1, delta / GrowTime);
            transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1, grown);
        }
    }

    /// <summary>Hiện ra sau một lúc, để từng mũi chỉ chạy nối nhau.</summary>
    sealed class AppearLater : MonoBehaviour
    {
        public float Delay;

        void Awake() => transform.localScale = Vector3.zero;

        void Update()
        {
            Delay -= Time.deltaTime;
            if (Delay > 0) return;
            transform.localScale = Vector3.one;
            Destroy(this);
        }
    }

    /// <summary>Khung viền quanh một ô.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class Frame : MaskableGraphic
    {
        const float Thickness = 3;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            Quad(mesh, r.xMin, r.yMin, r.xMax, r.yMin + Thickness);
            Quad(mesh, r.xMin, r.yMax - Thickness, r.xMax, r.yMax);
            Quad(mesh, r.xMin, r.yMin + Thickness, r.xMin + Thickness, r.yMax - Thickness);
            Quad(mesh, r.xMax - Thickness, r.yMin + Thickness, r.xMax, r.yMax - Thickness);
        }

        void Quad(VertexHelper mesh, float left, float bottom, float right, float top)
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
}
