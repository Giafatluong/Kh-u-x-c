using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Danh sách hình trong thư mục Art, để game nạp được lúc chạy.
    /// File Resources/ArtLibrary.asset do Editor/ArtImporter.cs tự ghi, đừng sửa tay.
    /// </summary>
    public sealed class ArtLibrary : ScriptableObject
    {
        public const string ResourceName = "ArtLibrary";

        public Sprite[] Sprites = new Sprite[0];
    }
}
