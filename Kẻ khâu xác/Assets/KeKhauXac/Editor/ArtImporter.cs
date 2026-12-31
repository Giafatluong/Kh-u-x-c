using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KeKhauXac.Game;
using UnityEditor;
using UnityEngine;

namespace KeKhauXac.EditorTools
{
    /// <summary>
    /// Nhập hình pixel trong thư mục Art: giữ nguyên màu, cỡ và viền, không làm mịn.
    /// Sau đó ghi danh sách hình cùng các điểm nối trong bo-phan.json vào Resources/ArtLibrary.asset.
    /// </summary>
    sealed class ArtImporter : AssetPostprocessor
    {
        const string ArtFolder = "Assets/KeKhauXac/Art";
        const string JointsFile = ArtFolder + "/bo-phan.json";
        const string ScrapPaper = ArtFolder + "/Cards/part_scrap_paper.png";
        const string ResourcesFolder = "Assets/KeKhauXac/Resources";
        const string LibraryPath = ResourcesFolder + "/" + ArtLibrary.ResourceName + ".asset";

        /// <summary>Tăng số này mỗi khi đổi cách xử lý, để Unity nhập lại mọi hình.</summary>
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ArtFolder + "/", StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            settings.spritePixelsPerUnit = 100;
            // Mảnh giấy kéo dài được mà mép rách không bị méo.
            settings.spriteBorder = assetPath == ScrapPaper ? new Vector4(6, 6, 6, 6) : Vector4.zero;
            importer.SetTextureSettings(settings);
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            // Game đọc điểm ảnh để xoay tay, nghiêng đầu, dựng trang giấy lớn và tìm chỗ khâu chỉ.
            importer.isReadable = true;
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
            ReadJoints(out var joints, out var bodies);

            var library = AssetDatabase.LoadAssetAtPath<ArtLibrary>(LibraryPath);
            if (library == null)
            {
                // File có đó mà chưa nạp được thì để yên, lần sau thử lại.
                if (File.Exists(LibraryPath)) return;
                if (!AssetDatabase.IsValidFolder(ResourcesFolder)) AssetDatabase.CreateFolder("Assets/KeKhauXac", "Resources");
                library = ScriptableObject.CreateInstance<ArtLibrary>();
                library.Sprites = sprites;
                library.Joints = joints;
                library.Bodies = bodies;
                AssetDatabase.CreateAsset(library, LibraryPath);
                return;
            }
            if (library.Sprites.SequenceEqual(sprites) && library.Joints.SequenceEqual(joints) && library.Bodies.SequenceEqual(bodies)) return;
            library.Sprites = sprites;
            library.Joints = joints;
            library.Bodies = bodies;
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
        }

        // ---------- Điểm nối ----------

        static readonly Regex JointsOfImage = new Regex(@"""(\w+)""\s*:\s*\{(?:[^{}]*?)""joints""\s*:\s*\{([^{}]*)\}");
        static readonly Regex Point = new Regex(@"""(\w+)""\s*:\s*\[\s*(-?\d+)\s*,\s*(-?\d+)\s*\]");
        static readonly Regex Recipe = new Regex(@"""(\w+)""\s*:\s*\{([^{}]*""torso""[^{}]*)\}");
        static readonly Regex Entry = new Regex(@"""(\w+)""\s*:\s*""([^""]*)""");

        /// <summary>JsonUtility không đọc được bảng có tên tùy ý, nên lấy thẳng hai mục cần dùng: images và enemies.</summary>
        static void ReadJoints(out ArtJoint[] joints, out ArtBody[] bodies)
        {
            var json = File.Exists(JointsFile) ? File.ReadAllText(JointsFile) : "";
            joints = (from Match image in JointsOfImage.Matches(json)
                      from Match point in Point.Matches(image.Groups[2].Value)
                      select new ArtJoint { Image = image.Groups[1].Value, Name = point.Groups[1].Value, X = int.Parse(point.Groups[2].Value), Y = int.Parse(point.Groups[3].Value) }).ToArray();
            bodies = (from Match recipe in Recipe.Matches(json) select BodyOf(recipe)).ToArray();
            if (joints.Length == 0 || bodies.Length == 0) Debug.LogWarning($"Không đọc được điểm nối trong {JointsFile}, zombie và địch sẽ không ghép được hình.");
        }

        static ArtBody BodyOf(Match recipe)
        {
            var parts = new Dictionary<string, string>();
            foreach (Match entry in Entry.Matches(recipe.Groups[2].Value)) parts[entry.Groups[1].Value] = entry.Groups[2].Value;
            string Get(string name) => parts.TryGetValue(name, out var file) ? file : "";
            return new ArtBody { Enemy = recipe.Groups[1].Value, Head = Get("head"), Torso = Get("torso"), ArmLeft = Get("arm_left"), ArmRight = Get("arm_right"), Leg = Get("leg") };
        }
    }
}
