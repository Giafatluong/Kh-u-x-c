# Kẻ Khâu Xác: hướng dẫn cho trợ lý code

Đọc file này trước khi làm việc trong dự án. Luật chơi đầy đủ nằm ở `Docs/GDD.md`, hãy mở nó khi cần chi tiết.

## Cách làm việc với chủ dự án

- Chủ dự án là Phát. Trả lời bằng tiếng Việt, ngắn gọn, có ví dụ trận đấu cụ thể khi giải thích luật.
- Bản GDD gốc nằm ở https://claude.ai/artifact/VEd2fwuMQxfEG663EhSy73. `Docs/GDD.md` chỉ là bản chép, có ghi ngày chép ở đầu file. Nếu hai bản khác nhau thì bản gốc đúng.
- Không tự đổi hướng cốt lõi của game. Thấy luật có lỗ hổng thì chỉ ra và đề xuất cách vá.
- Mọi con số cân bằng là tạm tính, sẽ còn đổi sau khi chơi thử.

## Chia việc giữa hai trợ lý

- **Antigravity lo git:** tạo kho, commit, nhánh, đẩy lên mạng, `.gitignore`.
- **Claude lo code** trong `Assets/KeKhauXac/`, cùng với file này và `Docs/`. Claude không đụng tới git.
- **Codex làm việc Phát giao riêng**, mỗi việc một file trong `Docs/giao-viec/`. Chỉ sửa những file mà file giao việc cho phép. Trong lúc đó Claude không sửa code, xong thì Claude đọc lại.
- Hai bên không sửa code cùng lúc. Antigravity thấy lỗi trong code thì báo Phát, hoặc chỉ sửa khi Phát bảo.
- Commit khi Claude đã báo xong một phần, để mỗi commit là một bản chạy được.

## Game là gì

Roguelite 2D tự động chiến đấu, xây đội hình. Người chơi nhặt bộ phận từ kẻ thù đã hạ, khâu thành zombie, xếp 6 ô (3 trước, 3 sau) rồi xem bầy tự đánh. Trong trận người chơi không cần bấm gì.

Bốn trụ cột:
1. **Tự chế ra lính.** Ghép từng phần, không mua lính có sẵn kỹ năng.
2. **Kẻ địch là nguyên liệu.** Chọn đánh ai cũng là chọn sẽ nhặt được gì.
3. **Thắng thua quyết định trước trận.**
4. **Luôn hiểu vì sao thua.** Mỗi đòn và mỗi lần kích hoạt phải đọc được.

Mỗi zombie có tối đa 6 loại phần:

| Phần | Quyết định | Bắt buộc |
|---|---|---|
| Đầu | Khi nào ra đòn | Có |
| Thân | Chịu được bao nhiêu | Có |
| Tay | Ra đòn gì | Có |
| Chân | Nhanh hay chậm, né hay trụ | Không |
| Não | Đánh ai | Không |
| Gen | Phá một luật, kèm một tật, tối đa 2 gen | Không |

## Cốt truyện (chốt tạm)

Một phe bác sĩ bí mật chế vũ khí sinh học và cần một loại máu thống nhất được mọi bộ phận. Bạn là người khâu xác ở nhà xác, phát hiện ra họ nên bị Cảnh sát trưởng bắt. Họ tiêm huyết thanh, tim bạn ngừng đập, họ ghi "thất bại", phân xác bạn rồi vứt phần còn lại ra bãi xác. Thật ra ý thức của bạn đã hòa vào máu. Bạn tự khâu mình, dựng bầy quái và báo thù, cho tới Nhà khoa học. Bạn nhớ mọi thứ từ đầu, không có chuyện mất trí nhớ. Game có hai kết thúc: Bá chủ, hoặc Hi sinh để dập dịch. Chi tiết ở mục 9 của GDD.

## Kỹ thuật

- Unity `6000.3.18f1`, 2D URP, Input System mới (không dùng `UnityEngine.Input` cũ), giao diện uGUI.
- Mở `Assets/Scenes/SampleScene.unity` rồi bấm Play. `GameController` tự dựng toàn bộ giao diện bằng code, không gắn gì vào scene.

```
Assets/KeKhauXac/
  Scripts/Core/          Luật chơi, C# thuần, KHÔNG được dùng UnityEngine
    Parts.cs             Toàn bộ bộ phận và chỉ số (PartCatalog), bản cấp 2
    Combos.cs            8 combo Đầu, Thân, Tay trên một zombie và thưởng của chúng (ComboCatalog)
    ZombieBuild.cs       Khâu, tháo, độ bền, máu tối đa, câu mô tả của một zombie. Piece là một bộ phận kèm độ bền
    Enemies.cs           Địch, đột biến, trùm, trận cuối, đội hình từng trận (Encounter)
    Abilities.cs         11 thẻ khả năng, 2 cấp, 4 tiến hóa (AbilityCatalog) và bộ thẻ đang có (AbilitySet)
    Battle.cs            Mô phỏng trọn một trận, trả về BattleReport
    Run.cs               Một run: chọn đường, kho, Thịt, cửa hàng, vá, ghép cấp, nhặt đồ, khả năng, kết thúc (RunRules)
    Unlocks.cs           ADN: bộ phận nào phải mở khóa, giá, tiền thưởng, và phần ADN của Profile, Run
    RunSave.cs           Lưu và mở lại run đang dở (Run.Save, Run.Load), SavedRandom
    RunEvents.cs         Các sự kiện trước trận (EventCatalog) và kết quả từng lựa chọn (phần Event của Run)
    Bodies.cs            6 cơ thể khởi đầu và 5 phần cơ thể ẩn
    Profile.cs           Tiến trình giữa các run: thứ đã mở, trùm run trước, kết thúc đã xem
    Codex.cs             Cuốn sổ: bộ phận từng có (Profile.SeenParts), thứ tự trang và chỗ kiếm từng món
  Scripts/Game/          Giao diện Unity
    GameController.cs    Bàn khâu, nhặt đồ, chọn khả năng
    GameController.Battle.cs   Phát lại trận đấu, nút Bỏ qua, bảng số liệu
    GameController.Menu.cs     Menu chính (ShowMenu) và cuốn sổ (ShowCodex)
    GameController.Screens.cs  Bãi xác, chọn đường, hai kết thúc
    GameController.Events.cs   Màn sự kiện
    GameController.Save.cs     Lưu run, Chơi tiếp, nút Về menu và nút tắt tiếng
    Sounds.cs            Âm thanh tự tạo bằng công thức, không cần file
    ProfileStore.cs      Lưu Profile ra tien-trinh.json trong Application.persistentDataPath
    CardView.cs          Lá bài nhỏ và chuyển động, BattleClock
    Ui.cs                Hàm dựng giao diện, màu, kéo thả
    Feel.cs              Phản ứng khi rê, nhấn, kéo, khâu, mua: phóng, nghiêng, viền sáng, nảy
    GameController.Field.cs    Chỗ của 12 lá bài trên sân, khuôn mặt địch
    Art.cs               Tìm hình theo tên file, giấy, xoay hình không làm mịn
    Figure.cs            Ghép các mảnh thành một cơ thể liền, chỉ đỏ
    ArtLibrary.cs        Kiểu của Resources/ArtLibrary.asset
  Art/                   Hình gốc PNG. Thêm hay thay hình ở đây
  Editor/ArtImporter.cs  Nhập hình pixel, đọc điểm nối trong Art/bo-phan.json, tự ghi Resources/ArtLibrary.asset
  Tests/                 Bài kiểm tra EditMode cho Core
```

Quy tắc khi sửa code:
- **Luật nằm trong Core, giao diện nằm trong Game.** `Battle.Run` chạy xong cả trận rồi trả về danh sách `BattleEvent`, giao diện chỉ phát lại. Đừng tính sát thương trong giao diện.
- **Cùng seed phải ra cùng kết quả.** Trong Core chỉ dùng `System.Random` được truyền seed.
- **Thêm hiệu ứng mới vào trận** thì phát `BattleEvent` cho nó, và xử lý trong `Playback` ở `GameController.Battle.cs`. Nút Bỏ qua không chạy qua các sự kiện mà dựng thẳng kết quả từ `BattleReport` trong `SkipBattle`.
- **Trước khi thêm hay sửa màn hình, đọc `Docs/UI.md`.** Vùng ghi Đề xuất thì chờ Phát duyệt.
- **Thêm trường trạng thái vào `Run`** thì thêm vào `RunSave` và cả hai chiều lưu, mở. `RunSaveTests` chơi bừa rồi lưu mở sau từng bước để bắt lỗi quên. Đổi tên bộ phận, tên thẻ hay luật làm run cũ sai đi thì tăng `RunSave.CurrentVersion`. Trong `Run` chỉ gọi `random.Next()` và `random.Next(max)`, vì `SavedRandom` đếm số lần bốc qua hai hàm đó.
- **`Fighter.Slot` đổi trong trận** (Tay móc, Chân lò xo). Tìm zombie trong bầy thì dùng `StartSlot`, vẽ lá bài thì dùng `shownSlots`. Zombie mồi được gọi ra có `Summoned` và không thuộc bầy.
- **Thêm sự kiện** thì thêm một `EventDef` vào `EventCatalog.All`, cái giá ghi rõ trong `Price`. Muốn sự kiện sau nhớ lựa chọn trước thì dùng `Remember`, `Appears` và `FollowsUp`.
- **Đồ rơi, hàng bán và gen** phải lọc món chưa mở khóa: trong run dùng `Run.DropsOf`, `ShopPool`, `GenePool`, đừng đọc thẳng `Encounter.Drops`. Bộ phận mới muốn phải mở khóa thì thêm vào `Unlocks.Locked`.
- **Bài kiểm tra có mở giao diện** phải đổi `ProfileStore.FilePath` trước khi vào game, để không ghi đè tiến trình thật.
- **Lớp vẽ giao diện tự viết** (kế thừa `MaskableGraphic`) phải có `[RequireComponent(typeof(CanvasRenderer))]`, thiếu thì nó không hiện mà cũng không báo lỗi.
- **Thứ gì bấm hay kéo được** thì gắn `Feel.Tile`, `Feel.Sheet` hoặc `Feel.Card` (`Ui.Button` đã tự gắn). Thứ không bấm được thì đừng gắn. Bấm xong màn hình dựng lại, nên muốn món vừa đổi nảy lên thì ghi vào `changedSlot`, `changedPart` hoặc `changedZombie` trước khi gọi `ShowSewing`. Chuyển động dài 0,06 tới 0,15 giây và không được chặn thao tác.
- **Đổi luật** thì thêm hoặc sửa bài kiểm tra trong `Tests/`. Chạy ở Window > General > Test Runner > EditMode.
- Code C# tương thích C# 9 và .NET Standard 2.1. Tên trong code là tiếng Anh, chữ hiển thị và chú thích là tiếng Việt có dấu, lưu UTF-8.
- Không sửa tay các file `.csproj`, `.slnx`, `.meta`, và không đụng vào `Library/`, `Temp/`, `Logs/`.

## Hình vẽ

- Bộ hình pixel art do Phát duyệt ngày 30/12/2026. Bản gốc và hướng dẫn ở `ArtSource/pixel/` (đọc `HUONG-DAN.md`), hình nét mực cũ cất ở `ArtSource/cu/`. Cả hai nằm ngoài `Assets`.
- Đổi hình thì chép PNG đè lên file cùng tên trong `Art/`, và chép cả `bo-phan.json` vào `Art/` nếu cỡ hình hay điểm nối đổi. Không cần sửa code.
- `ArtImporter` giữ nguyên màu, cỡ và viền: Point, không nén, không mipmap, Full Rect. Đừng cắt hay phóng PNG, vì điểm nối tính theo đúng cỡ hình.
- Một điểm ảnh bằng 2 điểm giao diện. Phóng hình thì theo bội số của nửa điểm, `Art.Picture` đã lo việc này.
- `Figure.cs` ghép cơ thể liền theo điểm nối, cho cả zombie lẫn địch. Chỉ đỏ chỉ có trên zombie. Mỗi Tay vẽ thành một cặp, chỉ là hình, luật không đổi. Trùm hình người có mảnh tay trái và tay phải riêng, cao 132 điểm ảnh, và mỗi bản Nhà khoa học có đủ mảnh riêng (sửa 31/12/2026). Chưa gắn Chân thì vẽ `leg_normal`, hỏng Chân thì `leg_broken`.
- Hình bộ phận trùng tên với mã trong `Parts.cs`. Hình địch theo bảng trong `Art.cs`. Địch thường là người sống, dùng các mảnh `enemy_*`. Dân thường và Y tá có 4 khuôn mặt, chọn theo trận và ô (`FaceOf`), không bốc ngẫu nhiên lúc vẽ. Thêm mặt thì thêm mục `_5`, `_6` vào `bo-phan.json`.
- Lá bài: `CardPaper` cho lá bài đúng cỡ, `Page` cho trang giấy lớn (dựng từ hạt giấy của lá bài, không kéo giãn), `Scrap` cho mảnh giấy nhỏ. Mảnh có giấy thì tô bằng `Paint`, đừng gán `image.color`.
- Bộ phận cấp 2 dùng chung hình với cấp 1. Đệ trong trận cuối dùng chung hình với trùm của nó. Hiện không thiếu hình nào.
- `Resources/ArtLibrary.asset` do code tự ghi, đừng sửa tay, nhưng phải commit cùng `Art/` và các file `.meta`.

## Luật trận dễ làm sai

- Hai bên thay phiên từng con, người chơi đi trước, từ trên xuống, hàng trước rồi hàng sau.
- Con chỉ có đầu theo điều kiện (chó, y tá, nát, trùm đầu, sói, bác sĩ) không có lượt thường.
- Con chết được gỡ khỏi sân trước, rồi mới chạy hiệu ứng "khi đồng đội chết".
- Khi một zombie của người chơi chết, chạy theo thứ tự: Giám đốc nhà xác hồi máu, Ngòi nổ, Tang lễ, rồi Nhịp đập hoặc Dậy lần nữa. Xong mới tới con "khi đồng đội chết" và mới xét thắng thua. Con sống lại vẫn tính là đã chết. Thân phân hủy chạy trước Ngòi nổ. Zombie mồi (Phân đôi, Đại đói, Tay đào mộ) chỉ được gọi ra khi mọi con chết đã xử lý xong.
- Máu và sát thương đã cộng khả năng thì lấy qua `AbilitySet.MaxHpOf` và `AbilitySet.Boost`, đừng cộng lại ở giao diện.
- Cuối vòng chạy theo thứ tự: hồi máu, tự mất máu (trùm, Tay thối, Bom dịch hạch, Ký sinh), gọi thêm địch hoặc khâu lại đệ (vòng 3, 6, 9), dụng cụ của Nhà khoa học (mỗi 3 vòng), rồi mất máu từ vòng 11.
- Độ bền: Đầu thường, Tay cào, Chân cột là 3, Đầu, Tay, Chân khác là 2, Não là 1. Thân và Gen không mòn. Trúng đòn của địch đột biến thì phần bị nhắm mất 2, Dao mổ trừ 1 ở mọi phần. Zombie chết trong trận thì hết trận mất thêm 1 ở một phần ngẫu nhiên. Về 0 thì hỏng nhưng vẫn còn trên zombie, vá 1 Thịt được 1 độ bền. Đòn bị né hoặc bị chặn thì không làm mòn.
- Mất Đầu thì ra đòn khi đến lượt vào mục tiêu ngẫu nhiên, mất Tay thì cắn 1 sát thương, mất Chân thì đi cuối vòng từ vòng sau, mất Não thì đánh theo Tay. Có hai cái cùng loại thì cái mọc thêm bị trước.
- Lính tiêm tắt 1 gen và Vaccine vô hiệu Đầu tới hết trận, cả hai không trừ độ bền.
- `Battle` không được sửa zombie của người chơi. Nó ghi vào `Fighter.Worn`, còn `Run.Fight` mới trừ độ bền thật. Vẽ lá bài trong trận thì dùng `Fighter.Build`, đừng dùng bầy hiện tại.
- Đánh ngẫu nhiên (mất Đầu, gen Hai đầu) thắng Não. Não không đổi mục tiêu của đòn hồi máu. Não không tìm được ai thì đánh theo Tay.
- Combo tính riêng từng zombie và chỉ thưởng cho con đó. Phải đủ đúng Đầu, Thân, Tay còn dùng được, bản cấp 2 cũng tính. Hỏng một phần giữa trận là mất combo, riêng số đòn chặn đã nhận thì còn. Đọc combo qua `ZombieBuild.Combos`. Kết quả được nhớ lại, nên chỗ nào trong `ZombieBuild` đổi bộ phận hay độ bền thì phải xóa `combos`.
- Tài riêng của địch là các trường trong `EnemyDef` (`Guards`, `Regen`, `Rally`, `DeathBlast`, `Corrodes`...), câu cho người chơi đọc nằm ở `Trait`. Địch đột biến không phá riêng loại nào thì đặt `Mutated`, đừng coi `IsMutant` là luôn có `Breaks`. `Rally` không cộng dồn. Xác phình nổ ngay khi bị gỡ khỏi sân, trước Chuỗi xác nổ và Đại đói, và không né hay chặn được.
- Sát thương cộng thêm theo chặng nằm ở `Encounter.BonusDamage`, tính cả trùm. Câu tả đòn lấy qua `EnemyDef.CardText(bonusDamage)` để số trên màn hình đúng với trận.
- Xe bọc thép giảm 2 sát thương mỗi đòn, có thể còn 0. Bầy chỉ có đòn 2 sát thương thì không hạ được nó.
- Mỗi con kích hoạt tối đa 5 lần mỗi vòng.
- Gen Hai thân: con đó chiếm cả ô trước và ô sau, trúng cả đòn hàng trước lẫn đòn hàng sau. `Run.IsBlocked` cho biết ô bị chiếm.
- Thân lính chỉ đỡ đòn đánh, không nhận thay đòn hồi máu.
- Từ vòng 11 mọi con mất máu tăng dần. Hai bên cùng chết hết tính là thua.
- Máu tối đa: cộng Thân và Chân, nhân đôi nếu Khổng lồ, rồi trừ 2 nếu Đa chi (tối thiểu 1).

## Đã có

- Đủ bộ phận theo GDD: 8 đầu (thường, chó, y tá, lính, nát, trùm đầu, sói, bác sĩ), 8 thân (gầy, thường, béo, cảnh sát, y tế, thú, lính, phân hủy), 9 tay (cào, bom, súng, kim tiêm, vuốt, cưa, thối, móc, đào mộ), 5 chân (chó, nhện, cột, rết, lò xo), 9 gen (Hai đầu, Đa chi, Khổng lồ, Phân đôi, Ký sinh, Lai tạp, Bất ổn, Hai não, Hai thân), 5 não (chó săn, đồ tể, thợ săn, lính, báo thù). Não bán từ sau trùm đầu tiên, Tay cưa chỉ rơi ra từ Lính cưa.
- Độ bền và vá, 8 combo (Thiện xạ, Chó điên, Ca trực cuối, Đội phá cửa, Gai thịt, Ổ dịch, Sói đói, Phòng mổ), ghép 3 bộ phận giống nhau trong kho thành cấp 2.
- Một run gồm 12 trận, chia 3 chặng, trùm ở trận 4, 8 và 12. Thua 3 trận là hết run, thua trùm thì đánh lại trùm đó.
- Trùm chặng 1: Cảnh sát trưởng, Giám đốc nhà xác, Con đầu đàn. Chặng 2: Xe bọc thép, Kẻ thả mẫu, Siêu nhân thất bại. Chặng 3: Nhà khoa học mang Vaccine, Khí hoặc Dao mổ. Run đầu trùm cố định, các run sau không gặp lại trùm chặng 1 và 2 của run trước.
- Trước mỗi trận thường chọn 1 trong 2 điểm đến. Từ trận 3 có một điểm khó, nhặt nhiều hơn và có lọ gen.
- 11 loại địch thường: Dân thường, Cảnh sát, Thợ săn, Y tá, Lính phun lửa, Lính, Lính khiên (đỡ đòn cho con phía sau), Đồ tể (chém con nhiều máu nhất), Lính bắn tỉa (bắn con ít máu nhất), Lính khử trùng (cả hàng sau), Sĩ quan (đồng đội đánh mạnh thêm 1).
- 11 loại địch đột biến từ chặng 2, mỗi trận 2 con, chặng 3 là 3 con, không trùng nhau trong một trận: Lính cưa phá Tay, Kẻ nhai sọ phá Đầu, Chó gặm phá Chân, Kẻ hút não phá Não, Lính tiêm tắt Gen, Xác phình (chết thì nổ), Kẻ phun axit (ăn mòn ngẫu nhiên), Song sinh (2 lượt), Kẻ mọc lại (hồi 3), Mẹ ấu trùng (mỗi 2 vòng sinh một Ấu trùng), Kẻ trườn (né đòn đầu). Thắng thì nhặt thêm 1 món.
- Cửa hàng 10 Thịt mỗi trận, đổi hàng, mua zombie cơ bản. Kéo một bộ phận từ kho vào ô Bán lại để nhận 1 Thịt, trừ Gen và bộ phận đã hỏng. Nhặt bộ phận sau trận thắng.
- Chọn 1 trong 3 khả năng sau trận 2, 4, 6, 8 và 10. Lấy lại thẻ đã có thì lên cấp 2. Thường: Khí độc, Da dày, Móng bẩn, Chỉ thừa. Hiếm: Bầy đói, Tang lễ, Ngòi nổ, Xác hai lòng. Sử thi: Dậy lần nữa, Thần kinh chung, Khế ước máu (chỉ ra khi chưa thua trận nào). Tỉ lệ 70/25/5, sau trùm là 0/70/30, vừa thua thì chỉ ra thẻ Thường. Đổi thẻ 2 lần mỗi run, bỏ qua thì trận kế thêm 3 Thịt.
- 4 tiến hóa, tự chạy ở đầu trận khi thẻ cấp 2 và có bộ phận đi kèm trong bầy: Khí độc với Tay bom thành Bom dịch hạch, Bầy đói với Tay cào thành Đại đói, Ngòi nổ với Thân béo thành Chuỗi xác nổ, Dậy lần nữa với Đầu y tá thành Nghĩa địa bất tử.
- 6 cơ thể khởi đầu: Người đào mộ, Lính cứu hỏa, Bác sĩ điên, Người nuôi thú, Y tá trực đêm, Võ sĩ. Mở dần theo tiến trình.
- 5 phần cơ thể ẩn: Chân trái (Dò đường), Chân phải (Lách đi), Trái tim (Nhịp đập), Tay phải (Vá nhanh), Tay trái (Tháo khéo). Tìm được thì giữ mãi. Tay trái có được khi hy sinh một zombie trong sự kiện.
- 10 sự kiện: Bàn mổ bỏ hoang, Vũng máu còn ấm, Kẻ buôn xác, Trạm điện nhà xác, Xe cứu thương lật, Người còn sống, Người quen cũ (chỉ gặp sau khi thả Người còn sống), Phòng mẫu vật (mở khóa hẳn một bộ phận), Cuộn băng ghi hình, Ca trực đêm. Từ trận 2, mỗi lần chọn đường có 40% cơ hội một trận thường kèm sự kiện. Chọn xong mới vào bàn khâu.
- Từ run sau lần thắng đầu, hạ Nhà khoa học thì mở trận cuối. Thắng trận cuối thì chọn Bá chủ hoặc Hi sinh, và đánh lại được để xem kết kia.
- Tiến trình giữa các run được lưu. Run đang chơi dở cũng được lưu, trong trường `SavedRun` của `Profile`: khi sang bước mới, ngay sau mỗi trận, khi về menu và khi thoát.
- Trận đấu có tạm dừng, 2x, bỏ qua, xem lại và bảng số liệu.
- Menu chính: Run mới, Sổ khâu xác, Thoát, và hình cơ thể thật của bạn với 5 mảnh ẩn. Có run đang dở thì có thêm nút Chơi tiếp.
- Âm thanh: mỗi loại kích hoạt một tiếng riêng, chuỗi kích hoạt nối tiếp thì cao giọng dần. Tắt bật bằng nút ở góc trên bên trái.
- ADN: thắng một trận được 1, hạ trùm được 3. Dùng trong sổ để mở khóa 20 bộ phận, từ run sau mới có. Mở rồi thì giữ mãi. Tiến trình lưu từ trước khi có ADN được giữ mọi món từng có (`Profile.Prepare`).
- Sổ khâu xác: trang Mảnh ẩn và 6 trang bộ phận. Món chưa mở khóa là bóng đen, vẫn cho xem tác dụng, kèm giá ADN. Bộ phận mới trong `PartCatalog.All` tự vào sổ, địch mới có đồ rơi thì thêm vào `Codex.Droppers`.

## Chưa có

Bước tiếp theo: cấp khó, chờ Phát nói. Phát chưa chơi thử nên các con số mới chỉ cân bằng bằng bot.

Các hình còn thiếu ghi ở mục Hình vẽ.

## Những chỗ code tự chọn, Phát chưa chốt

- Phát bỏ thưởng hệ và thay bằng combo (31/12/2026): đủ bộ thì riêng con đó được thưởng. Ví dụ Đầu chó, Thân thú, Tay vuốt đã được Phát đồng ý. 7 bộ còn lại, tên, hiệu ứng và con số là code tự chọn, nằm trong `Combos.cs`.
- Gen Lai tạp và thẻ Xác hai lòng từng dựa vào hệ, nay đổi tác dụng và Phát đã chốt giữ (31/12/2026): Lai tạp cho combo chỉ cần 2 trong 3 bộ phận, Xác hai lòng cho zombie đang có combo thêm 3 máu (cấp 2 là 6).
- Phát thấy quân ta quá mạnh và muốn thêm địch, đột biến (31/12/2026). 5 địch thường, 6 đột biến, số con mỗi trận và mọi con số là code tự chọn. Kèm theo đó, từ chặng 3 mọi đòn của địch mạnh thêm 1, trận cuối thêm 2. Bot chơi cẩn thận từ thắng khoảng 80% số run xuống khoảng 60%.
- Địch thường có thêm 5 máu ở chặng 2 và 14 máu ở chặng 3. Ở trận cuối, Nhà khoa học, hai đệ và địch được gọi thêm có thêm 30 máu. GDD không có luật này, thêm vào vì thiếu nó thì quá dễ.
- Bộ có sẵn từ đầu và 20 món phải mở khóa. Giá 4 ADN, gen 6 ADN. Mở hết cần 92 ADN, khoảng 5 tới 6 run thắng. GDD nói ADN mở cả khả năng, nhưng Phát mới chốt phần bộ phận nên 11 thẻ khả năng vẫn có sẵn hết.
- Đánh lại trận cuối để xem kết kia thì không được ADN lần nữa.
- Ghép cấp là một nút bấm, không tự ghép. Chỉ ghép những bản nằm trong kho, bản mòn nhất dùng trước, bản cấp 2 ra còn mới. Tay vuốt cấp 2 cào thêm 1 lần, tay khác mạnh thêm 1.
- Tay cưa làm yếu cộng dồn, nhưng đòn của địch thấp nhất còn 1. Tay cưa có 2 độ bền.
- Bác sĩ điên giới hạn 3 zombie và Võ sĩ 5 zombie, tính theo số con chứ không khóa ô. Zombie cơ bản của Bác sĩ điên có sẵn hai Tay cào.
- Nhà khoa học trận cuối rút máu của đệ còn nhiều máu nhất.
- Tháo bộ phận tự do, không hỏng gì. GDD còn để mở câu hỏi này.
- Tháo khéo theo GDD là tháo một zombie mà không hỏng phần nào. Vì đang cho tháo tự do nên code đổi thành: mỗi trận, một zombie đã chết không bị mòn bộ phận nào. Phát chốt luật tháo thì xem lại.
- Nội dung, giá và tỉ lệ của 10 sự kiện. GDD chỉ có một ví dụ là hy sinh một zombie để lấy một bộ phận cấp 2.
- Không hy sinh được con cuối cùng, vì phải còn ít nhất một con để đánh trận sắp tới.
- Tay móc kéo địch lên ô trống hàng trước, hết ô trống thì đổi chỗ với con đứng trước nó.
- Tay đào mộ cấp 2 gọi mồi 3 máu. Zombie mồi tính vào giới hạn số zombie của cơ thể khởi đầu.
- Bất ổn chỉ đổi Đầu chính, và Đầu đổi ra luôn là loại khác. Đầu đã hỏng thì không đổi.
- Phát đã bỏ gen Bốn chân (30/12/2026). File lưu cũ có gen này vẫn mở được: gen biến mất, bộ Chân thứ hai về kho, ai đã mở khóa thì được trả 6 ADN.
- Mô tả đòn của địch hiện khi rê chuột vào lá bài, không còn in sẵn trên lá bài.
- Thần kinh chung chọn con cùng hàng ở ô sát trên, không có thì ô sát dưới.
- Đòn yếu đi vì Phân đôi hay Hai não thì thấp nhất còn 1, và không ảnh hưởng đòn hồi máu.
- Đội hình và quân số địch từng trận. Chỉ số từng con lấy theo GDD.
- Khổng lồ gắn Chân chó vẫn hành động cuối vòng.
- Tay kim tiêm chỉ hồi cho đồng đội đang mất máu, không tự hồi cho mình.
