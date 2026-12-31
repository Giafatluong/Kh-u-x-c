using System.Collections.Generic;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Tìm hình theo tên file trong thư mục Art. Hình nào chưa có thì trả về null và giao diện chỉ viết chữ.
    /// Hình bộ phận trùng tên với PartDef.Id, hình địch theo bảng dưới đây. Ghép thành cơ thể thì xem Figure.
    /// </summary>
    static class Art
    {
        const string ZombiePaper = "card_paper_zombie", EnemyPaper = "card_paper_enemy", MutantPaper = "card_paper_mutant", BossPaper = "card_paper_boss";
        const string ScrapPaper = "part_scrap_paper", TableBackground = "morgue_table_bg", PagePrefix = "page";

        /// <summary>Một điểm ảnh của hình bằng mấy điểm trên giao diện 1920x1080.</summary>
        public const float PixelSize = 2;

        static readonly Dictionary<EnemyDef, string> EnemyFiles = new Dictionary<EnemyDef, string>
        {
            [EnemyCatalog.Civilian] = "enemy_civilian",
            [EnemyCatalog.Police] = "enemy_police",
            [EnemyCatalog.Hunter] = "enemy_hunter",
            [EnemyCatalog.Nurse] = "enemy_nurse",
            [EnemyCatalog.Flamer] = "enemy_flamer",
            [EnemyCatalog.Soldier] = "enemy_soldier",
            [EnemyCatalog.Shield] = "enemy_shield",
            [EnemyCatalog.Butcher] = "enemy_butcher",
            [EnemyCatalog.Sniper] = "enemy_sniper",
            [EnemyCatalog.Cleaner] = "enemy_cleaner",
            [EnemyCatalog.Officer] = "enemy_officer",
            [EnemyCatalog.Sawyer] = "mutant_sawyer",
            [EnemyCatalog.SkullChewer] = "mutant_skull_chewer",
            [EnemyCatalog.GnawDog] = "mutant_gnaw_dog",
            [EnemyCatalog.BrainSucker] = "mutant_brain_sucker",
            [EnemyCatalog.Injector] = "mutant_injector",
            [EnemyCatalog.Bloater] = "mutant_bloater",
            [EnemyCatalog.Spitter] = "mutant_spitter",
            [EnemyCatalog.Twins] = "mutant_twins",
            [EnemyCatalog.Regrower] = "mutant_regrower",
            [EnemyCatalog.Brood] = "mutant_brood",
            [EnemyCatalog.Larva] = "mutant_larva",
            [EnemyCatalog.Crawler] = "mutant_crawler",
            [EnemyCatalog.PoliceChief] = "boss_police_chief",
            [EnemyCatalog.MorgueDirector] = "boss_morgue_director",
            [EnemyCatalog.PackLeader] = "boss_pack_leader",
            [EnemyCatalog.ArmoredTruck] = "boss_armored_truck",
            [EnemyCatalog.Releaser] = "boss_releaser",
            [EnemyCatalog.FailedSuperhuman] = "boss_failed_superhuman",
            [EnemyCatalog.ScientistVaccine] = "boss_scientist_vaccine",
            [EnemyCatalog.ScientistGas] = "boss_scientist_gas",
            [EnemyCatalog.ScientistScalpel] = "boss_scientist",
            [EnemyCatalog.FinalScientist] = "boss_scientist_final"
        };

        /// <summary>Màu trung bình của mảnh giấy, để pha ra đúng màu cần tô.</summary>
        static readonly Color ScrapColor = new Color32(208, 182, 134, 255);

        static ArtLibrary library;
        static Dictionary<string, Sprite> sprites;
        static readonly Dictionary<string, Vector2Int> joints = new Dictionary<string, Vector2Int>();
        static readonly Dictionary<string, ArtBody> bodies = new Dictionary<string, ArtBody>();
        // Hình dựng lúc chạy, giữ lại để khỏi dựng lần nữa.
        static readonly Dictionary<string, Sprite> baked = new Dictionary<string, Sprite>();

        static Art()
        {
            // Đệ trong trận cuối là xác trùm được khâu lại, nên dùng chung hình với trùm đó.
            foreach (var bosses in new[] { EnemyCatalog.FirstBosses, EnemyCatalog.SecondBosses })
                foreach (var boss in bosses)
                    EnemyFiles[EnemyCatalog.MinionOf(boss)] = EnemyFiles[boss];
        }

        public static Sprite Background => Find(TableBackground);
        public static Sprite Of(PartDef part) => part == null ? null : Find(part.Base.Id);
        public static Sprite Of(EnemyDef enemy) => EnemyFiles.TryGetValue(enemy, out var file) ? Find(file) : null;

        /// <summary>
        /// Địch này ghép từ mảnh nào. False là chỉ có một hình liền, như Chó gặm và Xe bọc thép.
        /// Face là số bất kỳ: địch có nhiều khuôn mặt (enemy_civilian_2, _3...) thì chọn theo số đó.
        /// </summary>
        public static bool TryGetBody(EnemyDef enemy, int face, out ArtBody body)
        {
            body = default;
            if (!EnemyFiles.TryGetValue(enemy, out var file) || !Load()) return false;
            int faces = 1;
            while (bodies.ContainsKey($"{file}_{faces + 1}")) faces++;
            int picked = face % faces + 1;
            return bodies.TryGetValue(picked == 1 ? file : $"{file}_{picked}", out body);
        }

        /// <summary>Điểm nối trên hình, tính từ góc trên bên trái.</summary>
        public static Vector2Int Joint(Sprite sprite, string name) =>
            joints.TryGetValue(sprite.name + ":" + name, out var point) ? point : new Vector2Int((int)sprite.rect.width / 2, 0);

        static bool Load()
        {
            if (sprites != null) return true;
            library = Resources.Load<ArtLibrary>(ArtLibrary.ResourceName);
            if (library == null) return false;
            sprites = new Dictionary<string, Sprite>();
            foreach (var sprite in library.Sprites)
                if (sprite != null) sprites[sprite.name] = sprite;
            foreach (var joint in library.Joints) joints[joint.Image + ":" + joint.Name] = new Vector2Int(joint.X, joint.Y);
            foreach (var body in library.Bodies) bodies[body.Enemy] = body;
            return true;
        }

        public static Sprite Find(string file) => !string.IsNullOrEmpty(file) && Load() && sprites.TryGetValue(file, out var found) ? found : null;

        // ---------- Giấy ----------

        static string PaperOf(EnemyDef enemy) =>
            enemy == null ? ZombiePaper : enemy.IsBoss || enemy.IsMinion ? BossPaper : enemy.IsMutant ? MutantPaper : EnemyPaper;

        /// <summary>Giấy của lá bài, đúng cỡ hình gốc. Không có địch là lá bài zombie. Giấy đã có màu riêng nên không tô thêm.</summary>
        public static Image CardPaper(this Image image, EnemyDef enemy = null)
        {
            var paper = Find(PaperOf(enemy));
            if (paper == null) return image;
            image.sprite = paper;
            image.color = Color.white;
            var shadow = image.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.45f);
            shadow.effectDistance = new Vector2(6, -6);
            return image;
        }

        /// <summary>Trang giấy lớn cỡ bất kỳ, cùng loại giấy với lá bài mà không bị kéo giãn.</summary>
        public static Image Page(this Image image, EnemyDef enemy = null)
        {
            var paper = Find(PaperOf(enemy));
            if (paper == null) return image;
            var size = image.rectTransform.sizeDelta;
            image.sprite = PageOf(paper, Mathf.RoundToInt(size.x / PixelSize), Mathf.RoundToInt(size.y / PixelSize));
            image.color = Color.white;
            return image;
        }

        public static Image Scrap(this Image image)
        {
            var color = image.color;
            image.sprite = Find(ScrapPaper);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1 / PixelSize;
            image.Paint(color);
            return image;
        }

        /// <summary>Tô một miếng giấy sao cho nhìn ra gần đúng màu này. Luôn dùng hàm này thay cho image.color với các mảnh có giấy.</summary>
        public static void Paint(this Image image, Color color)
        {
            if (image.sprite != null && (image.sprite.name == ScrapPaper || image.sprite.name.StartsWith(PagePrefix)))
            {
                // Màu sáng hơn giấy thì tối đi đều cả ba kênh, để không bị ngả sang màu khác.
                float r = color.r / ScrapColor.r, green = color.g / ScrapColor.g, b = color.b / ScrapColor.b;
                float brightest = Mathf.Max(1, r, green, b);
                var tint = new Color(r / brightest, green / brightest, b / brightest, color.a);
                // Màu của loại bộ phận chỉ nhuộm nhẹ, để giấy vẫn ra giấy và chữ đen còn đọc được. Ô tối thì giữ nguyên màu.
                bool dark = Mathf.Max(color.r, color.g, color.b) < 0.45f;
                color = dark ? tint : Color.Lerp(tint, new Color(1, 1, 1, color.a), 0.4f);
            }
            image.color = color;
        }

        // ---------- Đặt hình ----------

        /// <summary>Đặt một hình vào giữa khung. Chỉ phóng theo nửa điểm một để nét pixel còn đều.</summary>
        public static Image Picture(Transform parent, Sprite sprite, float x, float y, float w, float h, bool flip = false)
        {
            float width = sprite.rect.width, height = sprite.rect.height;
            float fit = Mathf.Min(w / width, h / height);
            float zoom = fit < 1 ? fit : Mathf.Floor(fit * 2) / 2;
            var image = Ui.Panel("Picture", parent, Mathf.Round(x + (w - width * zoom) / 2), Mathf.Round(y + (h - height * zoom) / 2), width * zoom, height * zoom, Color.white);
            image.sprite = sprite;
            image.raycastTarget = false;
            if (flip) image.rectTransform.localScale = new Vector3(-1, 1, 1);
            return image;
        }

        // ---------- Hình dựng lúc chạy ----------

        /// <summary>Bóng trắng của một hình, phủ lên để làm nó lóe sáng.</summary>
        public static Sprite White(Sprite sprite)
        {
            var key = "white:" + sprite.name;
            if (baked.TryGetValue(key, out var white)) return white;
            var pixels = sprite.texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
            return Bake(key, sprite.texture.width, sprite.texture.height, pixels);
        }

        /// <summary>
        /// Xoay hình theo chiều kim đồng hồ quanh một điểm, không làm mịn, rồi cắt sát. Center là chỗ của điểm đó trên hình mới.
        /// </summary>
        public static Sprite Turn(Sprite sprite, Vector2 around, float degrees, out Vector2Int center)
        {
            var key = $"turn{degrees}:{sprite.name}";
            if (baked.TryGetValue(key, out var turned))
            {
                center = joints[key];
                return turned;
            }
            int width = sprite.texture.width, height = sprite.texture.height, reach = width + height;
            var source = sprite.texture.GetPixels32();
            float cos = Mathf.Cos(degrees * Mathf.Deg2Rad), sin = Mathf.Sin(degrees * Mathf.Deg2Rad);
            var found = new Dictionary<Vector2Int, Color32>();
            int left = reach, right = -reach, top = reach, bottom = -reach;
            for (int y = -reach; y <= reach; y++)
                for (int x = -reach; x <= reach; x++)
                {
                    int px = Mathf.FloorToInt(around.x + x * cos + y * sin), py = Mathf.FloorToInt(around.y - x * sin + y * cos);
                    if (px < 0 || py < 0 || px >= width || py >= height) continue;
                    var color = source[(height - 1 - py) * width + px];
                    if (color.a == 0) continue;
                    found[new Vector2Int(x, y)] = color;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    top = Mathf.Min(top, y);
                    bottom = Mathf.Max(bottom, y);
                }
            int newWidth = right - left + 1, newHeight = bottom - top + 1;
            var pixels = new Color32[newWidth * newHeight];
            foreach (var pixel in found) pixels[(bottom - pixel.Key.y) * newWidth + pixel.Key.x - left] = pixel.Value;
            joints[key] = center = new Vector2Int(-left, -top);
            return Bake(key, newWidth, newHeight, pixels);
        }

        /// <summary>Mép trái và mép phải của hình ở một hàng, để biết đặt mũi chỉ vào đâu.</summary>
        public static void Edges(Sprite sprite, int row, out int left, out int right)
        {
            var texture = sprite.texture;
            left = 0;
            right = texture.width - 1;
            while (left < right && texture.GetPixel(left, texture.height - 1 - row).a == 0) left++;
            while (right > left && texture.GetPixel(right, texture.height - 1 - row).a == 0) right--;
        }

        /// <summary>
        /// Dựng trang giấy từ giấy lá bài: mép rách lấy ở góc dưới bên trái và soi gương nối tiếp nhau, ruột là các hạt giấy rải từ khoảng giấy sạch.
        /// </summary>
        static Sprite PageOf(Sprite paper, int width, int height)
        {
            var key = $"{PagePrefix}{width}x{height}:{paper.name}";
            if (baked.TryGetValue(key, out var page)) return page;
            const int edge = 5;
            var clean = new RectInt(28, 24, 20, 42);
            int paperWidth = paper.texture.width, paperHeight = paper.texture.height;
            var source = paper.texture.GetPixels32();
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    // Tính từ mép gần nhất. Trong ảnh của Unity thì hàng 0 là hàng dưới cùng.
                    int side = Mathf.Min(x, width - 1 - x), end = Mathf.Min(y, height - 1 - y);
                    int px, py;
                    if (side < edge && end < edge) { px = side; py = end; }
                    else if (side < edge) { px = side; py = edge + Bounce(y, 26); }
                    else if (end < edge) { px = edge + Bounce(x, 60); py = end; }
                    else { px = clean.x + Scatter(x / 2, y, clean.width); py = paperHeight - 1 - clean.y - Scatter(y, x / 2, clean.height); }
                    pixels[y * width + x] = source[py * paperWidth + px];
                }
            return Bake(key, width, height, pixels);
        }

        /// <summary>Đi tới rồi đi lui trong khoảng 0 tới length - 1.</summary>
        static int Bounce(int value, int length)
        {
            int step = value % (length * 2);
            return step < length ? step : length * 2 - 1 - step;
        }

        /// <summary>Số trông như ngẫu nhiên từ 0 tới length - 1, nhưng cùng một chỗ thì luôn ra cùng một số.</summary>
        static int Scatter(int a, int b, int length)
        {
            unchecked
            {
                uint mixed = (uint)(a * 374761393 + b * 668265263);
                mixed = (mixed ^ (mixed >> 13)) * 1274126177;
                return (int)((mixed ^ (mixed >> 16)) % (uint)length);
            }
        }

        static Sprite Bake(string name, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return baked[name] = sprite;
        }
    }
}
