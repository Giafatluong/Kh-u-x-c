using System.Linq;
using KeKhauXac.Core;
using UnityEngine;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Chỗ của 12 lá bài. Bàn khâu và trận đấu dùng chung cách xếp, bàn khâu chỉ thu nhỏ lại để còn chỗ cho cửa hàng và kho.
    /// Ô có trùm đứng thì rộng ra theo lá bài của trùm.
    /// </summary>
    public sealed partial class GameController
    {
        const float FieldGap = 8, ColumnGap = 12, FieldMargin = 20;
        const float SewingScale = 0.75f, SewingHeight = 652;

        /// <summary>Bề ngang của một khả năng trong hàng ngang ở trận đấu, kể cả khe hở.</summary>
        const float AbilityStep = 178;

        float fieldScale = 1;
        readonly bool[] bigSlots = new bool[Battle.SlotCount];

        void SetField(bool sewing)
        {
            float tallest = Mathf.Max(ColumnHeight(true, 0), ColumnHeight(true, Battle.RowSize));
            fieldScale = sewing ? Mathf.Min(SewingScale, SewingHeight / tallest) : 1;
        }

        void SetBigSlots(EnemyDef[] slots)
        {
            for (int i = 0; i < bigSlots.Length; i++) bigSlots[i] = CardView.IsBig(slots[i]);
        }

        bool IsBig(bool enemy, int slot) => enemy && bigSlots[slot];
        float SlotHeight(bool enemy, int slot) => IsBig(enemy, slot) ? CardView.BigHeight : CardView.Height;
        float ColumnWidthOf(bool enemy, int first) => Enumerable.Range(first, Battle.RowSize).Any(i => IsBig(enemy, i)) ? CardView.BigWidth : CardView.Width;
        float ColumnHeight(bool enemy, int first) => Enumerable.Range(first, Battle.RowSize).Sum(i => SlotHeight(enemy, i)) + FieldGap * (Battle.RowSize - 1);

        /// <summary>Tâm của một ô, tính từ góc trên bên trái màn hình. Hàng trước của hai bên quay mặt vào giữa.</summary>
        Vector2 SlotCenter(bool enemy, int slot)
        {
            int first = slot < Battle.RowSize ? 0 : Battle.RowSize;
            float front = ColumnWidthOf(enemy, 0), back = ColumnWidthOf(enemy, Battle.RowSize), total = front + ColumnGap + back;
            // Tính như người chơi đứng bên trái, rồi lật lại cho địch.
            float x = first == 0 ? back + ColumnGap + front / 2 : back / 2;
            // Thu nhỏ thì đứng giữa khoảng trống cạnh lá bài lớn.
            float left = fieldScale == 1 ? FieldMargin : (CenterX - total * fieldScale) / 2;
            x = left + x * fieldScale;

            float tallest = Mathf.Max(ColumnHeight(enemy, 0), ColumnHeight(enemy, Battle.RowSize));
            float y = (tallest - ColumnHeight(enemy, first)) / 2 + SlotHeight(enemy, slot) / 2;
            for (int i = first; i < slot; i++) y += SlotHeight(enemy, i) + FieldGap;
            return new Vector2(enemy ? ScreenWidth - x : x, FieldTop + y * fieldScale);
        }

        float PlayerX(int slot) => SlotCenter(false, slot).x - CardView.Width * fieldScale / 2;
        float PlayerY(int slot) => SlotCenter(false, slot).y - CardView.Height * fieldScale / 2;

        void DrawColumnTitles()
        {
            foreach (var enemy in new[] { false, true })
                foreach (var slot in new[] { 0, Battle.RowSize })
                    Ui.Label(root, slot == 0 ? "Hàng trước" : "Hàng sau", SlotCenter(enemy, slot).x - 100, 48, 200, 20, 15, Ui.Light);
        }

        /// <summary>Khuôn mặt của địch ở một ô. Tính từ trận và ô, nên bàn khâu, trận đấu và xem lại đều thấy cùng một mặt.</summary>
        int FaceOf(Encounter encounter, int slot) => encounter.Name.Sum(c => c) + slot;
    }
}
