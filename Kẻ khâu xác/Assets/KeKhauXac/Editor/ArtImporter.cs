using System;
using System.IO;
using System.Linq;
using KeKhauXac.Game;
using UnityEditor;
using UnityEngine;

namespace KeKhauXac.EditorTools
{
    /// <summary>
    /// Nhập hình trong thư mục Art. File PNG gốc giữ nguyên, chỉ bản Unity nhập vào mới được xử lý:
    /// bỏ nền giấy, giữ nét mực và cắt sát hình. Sau đó ghi danh sách hình vào Resources/ArtLibrary.asset.
    /// </summary>
    sealed class ArtImporter : AssetPostprocessor
    {
        const string ArtFolder = "Assets/KeKhauXac/Art";
        const string PaperFolder = ArtFolder + "/Cards/";
        const string ResourcesFolder = "Assets/KeKhauXac/Resources";
        const string LibraryPath = ResourcesFolder + "/" + ArtLibrary.ResourceName + ".asset";

        // Tối hơn InkDark là mực đặc, sáng hơn PaperLight là giấy, ở giữa thì mờ dần.
        const float InkDark = 0.28f, PaperLight = 0.52f;
        const float Margin = 1.04f;
        static readonly Color32 Ink = new Color32(0x2a, 0x20, 0x1c, 0xff);

        /// <summary>Tăng số này mỗi khi đổi cách xử lý, để Unity nhập lại mọi hình.</summary>
        public override uint GetVersion() => 1;

        bool IsArt => assetPath.StartsWith(ArtFolder + "/", StringComparison.Ordinal);
        bool IsPaper => assetPath.StartsWith(PaperFolder, StringComparison.Ordinal);

        void OnPreprocessTexture()
        {
            if (!IsArt) return;
            var importer = (TextureImporter)assetImporter;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.maxTextureSize = IsPaper ? 2048 : 512;
            // Lấy alpha từ độ sáng để chắc chắn có kênh alpha, rồi tính lại ở bước sau.
            if (!IsPaper) importer.alphaSource = TextureImporterAlphaSource.FromGrayScale;
        }

        void OnPostprocessTexture(Texture2D texture)
        {
            if (!IsArt || IsPaper) return;
            int width = texture.width, height = texture.height;
            var ink = texture.GetPixels32().Select(p =>
            {
                float light = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
                return Mathf.SmoothStep(1, 0, Mathf.InverseLerp(InkDark, PaperLight, light));
            }).ToArray();

            var frame = FrameOf(ink, width, height);
            var result = new Color32[ink.Length];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var color = Ink;
                    color.a = (byte)Mathf.RoundToInt(255 * Sample(ink, width, height,
                        frame.x + (x + 0.5f) / width * frame.width - 0.5f, frame.y + (y + 0.5f) / height * frame.height - 0.5f));
                    result[y * width + x] = color;
                }
            texture.SetPixels32(result);
            texture.Apply(true);
        }

        /// <summary>Khung vuông ôm sát hình vẽ. Hàng hay cột chỉ có vài chấm lẻ thì coi là giấy.</summary>
        static Rect FrameOf(float[] ink, int width, int height)
        {
            const int minDots = 3;
            var columns = Enumerable.Range(0, width).Where(x => Enumerable.Range(0, height).Count(y => ink[y * width + x] > 0.5f) >= minDots).ToList();
            var rows = Enumerable.Range(0, height).Where(y => Enumerable.Range(0, width).Count(x => ink[y * width + x] > 0.5f) >= minDots).ToList();
            if (columns.Count == 0 || rows.Count == 0) return new Rect(0, 0, width, height);
            float size = Mathf.Max(columns.Last() - columns[0], rows.Last() - rows[0]) * Margin;
            return new Rect((columns[0] + columns.Last() - size) / 2, (rows[0] + rows.Last() - size) / 2, size, size);
        }

        static float Sample(float[] ink, int width, int height, float x, float y)
        {
            int left = Mathf.FloorToInt(x), bottom = Mathf.FloorToInt(y);
            float At(int px, int py) => px < 0 || py < 0 || px >= width || py >= height ? 0 : ink[py * width + px];
            return Mathf.Lerp(
                Mathf.Lerp(At(left, bottom), At(left + 1, bottom), x - left),
                Mathf.Lerp(At(left, bottom + 1), At(left + 1, bottom + 1), x - left), y - bottom);
        }

        // ---------- Danh sách hình ----------

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (imported.Concat(deleted).Concat(moved).Concat(movedFrom).Any(p => p.StartsWith(ArtFolder + "/", StringComparison.Ordinal)))
                EditorApplication.delayCall += UpdateLibrary;
        }

        [InitializeOnLoadMethod]
        static void CheckOnLoad()
        {
            EditorApplication.delayCall += UpdateLibrary;
            // Bấm Play ngay sau khi nhập hình thì delayCall chạy lúc đang chơi và bị bỏ qua, nên kiểm tra lại trước và sau khi chơi.
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode || change == PlayModeStateChange.EnteredEditMode) WriteLibrary();
            };
        }

        static void UpdateLibrary()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) WriteLibrary();
        }

        static void WriteLibrary()
        {
            if (!AssetDatabase.IsValidFolder(ArtFolder)) return;
            var sprites = AssetDatabase.FindAssets("t:Sprite", new[] { ArtFolder })
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>).Where(s => s != null).ToArray();

            var library = AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);
            if (library == null)
            {
                // File có đó mà chưa nạp được thì để yên, lần sau thử lại.
                if (File.Exists(LibraryPath)) return;
                if (!AssetDatabase.IsValidFolder(ResourcesFolder)) AssetDatabase.CreateFolder("Assets/KeKhauXac", "Resources");
                library = ScriptableObject.CreateInstance<ArtLibrary>();
                library.Sprites = sprites;
                AssetDatabase.CreateAsset(library, LibraryPath);
                return;
            }
            if (library.Sprites.SequenceEqual(sprites)) return;
            library.Sprites = sprites;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
        }
    }
}
