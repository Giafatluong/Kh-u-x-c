using System;
using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>Một điểm nối trên hình, ví dụ cổ hay vai. Gốc ở góc trên bên trái, y đi xuống.</summary>
    [Serializable]
    public struct ArtJoint
    {
        public string Image;
        public string Name;
        public int X;
        public int Y;
    }

    /// <summary>Một địch ghép từ những mảnh nào. Tên mảnh là tên file.</summary>
    [Serializable]
    public struct ArtBody
    {
        public string Enemy;
        public string Head;
        public string Torso;
        public string ArmLeft;
        public string ArmRight;
        public string Leg;
    }

    /// <summary>
    /// Danh sách hình trong thư mục Art và cách ghép chúng, để game nạp được lúc chạy.
    /// File Resources/ArtLibrary.asset do Editor/ArtImporter.cs tự ghi, đừng sửa tay.
    /// </summary>
    public sealed class ArtLibrary : ScriptableObject
    {
        public const string ResourceName = "ArtLibrary";

        public Sprite[] Sprites = new Sprite[0];
        public ArtJoint[] Joints = new ArtJoint[0];
        public ArtBody[] Bodies = new ArtBody[0];
    }
}
