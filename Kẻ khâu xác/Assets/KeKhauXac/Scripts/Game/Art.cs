using System.Collections.Generic;
using KeKhauXac.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeKhauXac.Game
{
    /// <summary>
    /// Tìm hình theo tên file trong thư mục Art. Hình nào chưa có thì trả về null và giao diện vẽ mảnh màu như cũ.
    /// Hình bộ phận trùng tên với PartDef.Id, hình địch theo bảng dưới đây.
    /// </summary>
    static class Art
    {
        const string ZombiePaper = "card_paper_zombie", EnemyPaper = "card_paper_enemy", ScrapPaper = "part_scrap_paper", TableBackground = "morgue_table_bg";

        static readonly Dictionary<EnemyDef, string> EnemyFiles = new Dictionary<EnemyDef, string>
        {
            [EnemyCatalog.Civilian] = "enemy_civilian",
            [EnemyCatalog.Police] = "enemy_police",
            [EnemyCatalog.Hunter] = "enemy_hunter",
            [EnemyCatalog.Nurse] = "enemy_nurse",
            [EnemyCatalog.Flamer] = "enemy_flamer",
            [EnemyCatalog.Soldier] = "enemy_soldier",
            [EnemyCatalog.Sawyer] = "mutant_sawyer",
            [EnemyCatalog.SkullChewer] = "mutant_skull_chewer",
            [EnemyCatalog.GnawDog] = "mutant_gnaw_dog",
            [EnemyCatalog.BrainSucker] = "mutant_brain_sucker",
            [EnemyCatalog.Injector] = "mutant_injector",
            [EnemyCatalog.PoliceChief] = "boss_police_chief",
            [EnemyCatalog.MorgueDirector] = "boss_morgue_director",
            [EnemyCatalog.PackLeader] = "boss_pack_leader",
            [EnemyCatalog.ArmoredTruck] = "boss_armored_truck",
            [EnemyCatalog.Releaser] = "boss_releaser",
            [EnemyCatalog.FailedSuperhuman] = "boss_failed_superhuman",
            [EnemyCatalog.ScientistVaccine] = "boss_scientist",
            [EnemyCatalog.ScientistGas] = "boss_scientist",
            [EnemyCatalog.ScientistScalpel] = "boss_scientist",
            [EnemyCatalog.FinalScientist] = "boss_scientist"
        };

        /// <summary>Màu trung bình của từng loại giấy, để pha ra đúng màu cần tô.</summary>
        static readonly Dictionary<string, Color> PaperColors = new Dictionary<string, Color>
        {
            [ZombiePaper] = new Color32(214, 189, 144, 255),
            [EnemyPaper] = new Color32(181, 184, 183, 255),
            [ScrapPaper] = new Color32(221, 201, 164, 255)
        };

        static Dictionary<string, Sprite> sprites;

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

        /// <summary>Hình tay vuốt vẽ ngược hướng với các tay khác, nên phải lật lại.</summary>
        public static bool FacesLeft(PartDef part) => part?.Base == PartCatalog.ArmTalon;

        public static Image ZombieCard(this Image image) => image.OnPaper(ZombiePaper);
        public static Image EnemyCard(this Image image) => image.OnPaper(EnemyPaper);
        public static Image Scrap(this Image image) => image.OnPaper(ScrapPaper);

        static Image OnPaper(this Image image, string paper)
        {
            var color = image.color;
            image.sprite = Find(paper);
            image.Paint(color);
            return image;
        }

        /// <summary>Tô một miếng giấy sao cho nhìn ra gần đúng màu này. Luôn dùng hàm này thay cho image.color với các mảnh có giấy.</summary>
        public static void Paint(this Image image, Color color)
        {
            if (image.sprite != null && PaperColors.TryGetValue(image.sprite.name, out var paper))
            {
                // Màu sáng hơn giấy thì tối đi đều cả ba kênh, để không bị ngả sang màu khác.
                float r = color.r / paper.r, green = color.g / paper.g, b = color.b / paper.b;
                float brightest = Mathf.Max(1, r, green, b);
                color = new Color(r / brightest, green / brightest, b / brightest, color.a);
            }
            image.color = color;
        }

        /// <summary>Đặt một hình nét mực vừa trong khung, giữ đúng tỉ lệ.</summary>
        public static Image Picture(Transform parent, Sprite sprite, float x, float y, float w, float h, bool flip = false)
        {
            var image = Ui.Panel("Picture", parent, x, y, w, h, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (flip) image.rectTransform.localScale = new Vector3(-1, 1, 1);
            return image;
        }

        static Sprite Find(string file)
        {
            if (sprites == null)
            {
                var library = Resources.Load<ArtLibrary>(ArtLibrary.ResourceName);
                if (library == null) return null;
                sprites = new Dictionary<string, Sprite>();
                foreach (var sprite in library.Sprites)
                    if (sprite != null) sprites[sprite.name] = sprite;
            }
            return sprites.TryGetValue(file, out var found) && found != null ? found : null;
        }
    }
}
