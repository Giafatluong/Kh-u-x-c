using System.Collections.Generic;
using System.Linq;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Ghép các mảnh thành một cơ thể liền bằng điểm nối trong bo-phan.json. Mọi số đo ở đây tính bằng điểm ảnh của hình,
    /// gốc ở góc trên bên trái của Thân, y đi xuống.
    /// </summary>
    sealed class Figure
    {
        sealed class Piece
        {
            public Sprite Sprite;
            public int X, Y;
            public bool Mirrored, Broken, IsHead, IsArm;
        }

        /// <summary>Hình đã vẽ ra màn hình.</summary>
        public sealed class View
        {
            public readonly List<Image> All = new List<Image>();
            public readonly List<Image> Heads = new List<Image>();
            public readonly List<Image> Arms = new List<Image>();
            public GameObject Threads;
        }

        const int HeadShift = 12, HeadDrop = 4, ExtraArmDrop = 7;
        const float HeadTilt = 10, ExtraArmTurn = 130;
        /// <summary>Gen Hai thân: hai Thân đứng lệch sang hai bên bấy nhiêu.</summary>
        const int TorsoShift = 9;
        /// <summary>Hình liền một khối vẽ nhỏ hơn các hình khác nên phóng to thêm.</summary>
        const float WholeZoom = 1.5f;

        static readonly Color BrokenTint = new Color(0.3f, 0.28f, 0.34f, 0.7f);
        static readonly Color32 ThreadLight = new Color32(0xd6, 0x24, 0x1e, 0xff), ThreadDark = new Color32(0x6e, 0x0e, 0x0e, 0xff);

        readonly List<Piece> pieces = new List<Piece>();
        /// <summary>Mỗi mũi chỉ dài 3 điểm. Across là mũi nằm ngang.</summary>
        readonly List<(int X, int Y, bool Across)> stitches = new List<(int, int, bool)>();
        int centerX;
        float zoom = 1;

        public bool IsEmpty => pieces.Count == 0;
        /// <summary>Hình liền một khối, không ghép từ mảnh.</summary>
        public bool IsWhole => zoom != 1;

        // ---------- Zombie ----------

        /// <summary>Broken là những ô đã hỏng thêm trong trận, chưa ghi vào build.</summary>
        public static Figure Of(ZombieBuild build, ICollection<SewSlot> broken)
        {
            var figure = new Figure();
            bool IsBroken(SewSlot slot) => build.IsBroken(slot) || broken.Contains(slot);

            // Chưa có Thân thì vẫn đặt các phần khác đúng chỗ của chúng.
            var torso = Art.Of(build[SewSlot.Torso]);
            var frame = torso != null ? torso : Art.Of(PartCatalog.TorsoNormal);
            if (frame == null) return figure;
            var secondTorso = Art.Of(build[SewSlot.Torso2]);
            int shift = secondTorso == null ? 0 : TorsoShift;
            var neck = Art.Joint(frame, "neck");
            var waist = Art.Joint(frame, "waist");
            var leftShoulder = Art.Joint(frame, "shoulder_left") - new Vector2Int(shift, 0);
            var rightFrame = secondTorso != null ? secondTorso : frame;
            var rightDrop = secondTorso == null ? Vector2Int.zero : new Vector2Int(shift, neck.y - Art.Joint(secondTorso, "neck").y);
            var rightShoulder = Art.Joint(rightFrame, "shoulder_right") + rightDrop;
            figure.centerX = waist.x;

            if (torso != null)
            {
                bool legsLost = build[SewSlot.Leg] != null && IsBroken(SewSlot.Leg);
                // Chưa gắn Chân thì vẽ đôi chân thường cho đủ người, không có tác dụng gì.
                var legs = legsLost ? Art.Find("leg_broken") : Art.Of(build[SewSlot.Leg]);
                if (legs == null) legs = Art.Find("leg_normal");
                if (legs != null) figure.Add(legs, "waist", waist);
            }

            var arm = Art.Of(build[SewSlot.Arm]);
            var secondArm = Art.Of(build[SewSlot.Arm2]);
            bool fourArms = secondArm != null && build.HasGene(GeneEffect.ExtraArm);
            if (fourArms)
            {
                var raised = Art.Turn(secondArm, new Vector2(secondArm.rect.width / 2, 5), ExtraArmTurn, out var center);
                figure.Add(raised, center, leftShoulder + new Vector2Int(-1, ExtraArmDrop), false, IsBroken(SewSlot.Arm2)).IsArm = true;
                figure.Add(raised, center, rightShoulder + new Vector2Int(1, ExtraArmDrop), true, IsBroken(SewSlot.Arm2)).IsArm = true;
            }
            // Cơ thể có sẵn hai Tay thì mỗi bên một cái, còn lại thì một Tay vẽ thành một cặp.
            bool oneEach = secondArm != null && !fourArms;
            var left = oneEach ? secondArm : arm;
            if (left != null) figure.Add(left, "shoulder", leftShoulder, false, IsBroken(oneEach ? SewSlot.Arm2 : SewSlot.Arm)).IsArm = true;
            if (arm != null) figure.Add(arm, "shoulder", rightShoulder, true, IsBroken(SewSlot.Arm)).IsArm = true;

            if (secondTorso != null) figure.Add(secondTorso, Vector2Int.zero, rightDrop);
            if (torso != null) figure.Add(torso, Vector2Int.zero, new Vector2Int(-shift, 0));

            var head = Art.Of(build[SewSlot.Head]);
            var secondHead = Art.Of(build[SewSlot.Head2]);
            if (secondHead != null) figure.AddTiltedHead(secondHead, neck, 1, IsBroken(SewSlot.Head2));
            if (head != null && secondHead != null) figure.AddTiltedHead(head, neck, -1, IsBroken(SewSlot.Head));
            else if (head != null) figure.Add(head, "neck", neck, false, IsBroken(SewSlot.Head)).IsHead = true;

            if (torso == null) return figure;
            if (secondHead != null)
            {
                figure.StitchNeck(neck.x - 8, neck.y, 4);
                figure.StitchNeck(neck.x + 8, neck.y, 4);
            }
            else if (head != null) figure.StitchNeck(neck.x, neck.y, 5);
            if (left != null) figure.StitchShoulder(torso, new Vector2Int(-shift, 0), true);
            if (arm != null) figure.StitchShoulder(rightFrame, rightDrop, false);
            figure.StitchWaist(torso, -shift);
            return figure;
        }

        void AddTiltedHead(Sprite head, Vector2Int neck, int side, bool broken)
        {
            var tilted = Art.Turn(head, new Vector2(head.rect.width / 2, head.rect.height / 2), HeadTilt * side, out _);
            var bottom = new Vector2Int((int)tilted.rect.width / 2, (int)tilted.rect.height - 1);
            Add(tilted, bottom, neck + new Vector2Int(side * HeadShift, HeadDrop), false, broken).IsHead = true;
        }

        // ---------- Địch ----------

        public static Figure Of(EnemyDef enemy, int face)
        {
            var figure = new Figure();
            var torso = Art.TryGetBody(enemy, face, out var body) ? Art.Find(body.Torso) : null;
            if (torso == null)
            {
                var whole = Art.Of(enemy);
                if (whole == null) return figure;
                figure.zoom = WholeZoom;
                figure.centerX = (int)whole.rect.width / 2;
                var piece = figure.Add(whole, Vector2Int.zero, Vector2Int.zero);
                piece.IsHead = piece.IsArm = true;
                return figure;
            }
            figure.centerX = Art.Joint(torso, "waist").x;
            Piece Attach(string file, string joint, string at, bool mirrored = false)
            {
                var sprite = Art.Find(file);
                return sprite == null ? new Piece() : figure.Add(sprite, joint, Art.Joint(torso, at), mirrored);
            }
            Attach(body.Leg, "waist", "waist");
            Attach(body.ArmLeft, "shoulder", "shoulder_left").IsArm = true;
            Attach(body.ArmRight, "shoulder", "shoulder_right", true).IsArm = true;
            figure.Add(torso, Vector2Int.zero, Vector2Int.zero);
            Attach(body.Head, "neck", "neck").IsHead = true;
            return figure;
        }

        // ---------- Đặt mảnh và chỉ ----------

        Piece Add(Sprite sprite, string joint, Vector2Int at, bool mirrored = false, bool broken = false) =>
            Add(sprite, Art.Joint(sprite, joint), at, mirrored, broken);

        /// <summary>Đặt hình sao cho điểm joint của nó trùng với điểm at trên Thân.</summary>
        Piece Add(Sprite sprite, Vector2Int joint, Vector2Int at, bool mirrored = false, bool broken = false)
        {
            int x = mirrored ? (int)sprite.rect.width - 1 - joint.x : joint.x;
            var piece = new Piece { Sprite = sprite, X = at.x - x, Y = at.y - joint.y, Mirrored = mirrored, Broken = broken };
            pieces.Add(piece);
            return piece;
        }

        void StitchNeck(int center, int y, int reach)
        {
            for (int x = center - reach; x <= center + reach; x += 2) stitches.Add((x, y, false));
        }

        void StitchShoulder(Sprite torso, Vector2Int at, bool leftSide)
        {
            float height = torso.rect.height;
            for (int y = Mathf.RoundToInt(height * 0.24f); y < Mathf.RoundToInt(height * 0.46f); y += 2)
            {
                Art.Edges(torso, y, out int left, out int right);
                stitches.Add((at.x + (leftSide ? left : right), at.y + y, true));
            }
        }

        void StitchWaist(Sprite torso, int shift)
        {
            int bottom = (int)torso.rect.height - 1;
            Art.Edges(torso, bottom - 1, out int left, out int right);
            for (int x = left + 1; x < right; x += 2) stitches.Add((shift + x, bottom, false));
        }

        // ---------- Vẽ ----------

        /// <summary>Vẽ sao cho thân nằm giữa ở x và chân chạm vạch baseline.</summary>
        public View Draw(Transform parent, float x, float baseline, float scale = Art.PixelSize) =>
            DrawAt(parent, x, baseline - pieces.Max(p => p.Y + p.Sprite.rect.height) * scale * zoom, scale * zoom);

        /// <summary>Vẽ sao cho đỉnh đầu chạm vạch top, dùng cho khung chỉ thấy nửa người trên.</summary>
        public View DrawFromTop(Transform parent, float x, float top, float scale = Art.PixelSize) =>
            DrawAt(parent, x, top - pieces.Min(p => p.Y) * scale * zoom, scale * zoom);

        View DrawAt(Transform parent, float x, float y, float scale)
        {
            var view = new View();
            float left = Mathf.Round(x - (centerX + 0.5f) * scale);
            y = Mathf.Round(y);
            foreach (var piece in pieces)
            {
                var image = Ui.Panel("Piece", parent, left + piece.X * scale, y + piece.Y * scale, piece.Sprite.rect.width * scale, piece.Sprite.rect.height * scale, piece.Broken ? BrokenTint : Color.white);
                image.sprite = piece.Sprite;
                image.raycastTarget = false;
                if (piece.Mirrored) image.rectTransform.localScale = new Vector3(-1, 1, 1);
                view.All.Add(image);
                if (piece.IsHead) view.Heads.Add(image);
                if (piece.IsArm) view.Arms.Add(image);
            }
            if (stitches.Count == 0) return view;

            var threads = Ui.Rect("Stitches", parent, left, y, 0, 0).gameObject.AddComponent<PixelDots>();
            threads.raycastTarget = false;
            threads.Scale = scale;
            foreach (var (sx, sy, across) in stitches)
                for (int i = -1; i <= 1; i++)
                    threads.Dots.Add((across ? sx + i : sx, across ? sy : sy + i, i < 1 ? ThreadLight : ThreadDark));
            view.Threads = threads.gameObject;
            return view;
        }
    }

    /// <summary>Những chấm vuông rời rạc vẽ chung trong một hình. Tọa độ tính từ góc trên bên trái, y đi xuống.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class PixelDots : MaskableGraphic
    {
        public readonly List<(int X, int Y, Color32 Color)> Dots = new List<(int, int, Color32)>();
        public float Scale = 1;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var dot in Dots)
            {
                var tint = dot.Color * color;
                float left = dot.X * Scale, top = -dot.Y * Scale;
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector3(left, top), tint, Vector2.zero);
                mesh.AddVert(new Vector3(left + Scale, top), tint, Vector2.zero);
                mesh.AddVert(new Vector3(left + Scale, top - Scale), tint, Vector2.zero);
                mesh.AddVert(new Vector3(left, top - Scale), tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
