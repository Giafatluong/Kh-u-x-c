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
    Parts.cs             Toàn bộ bộ phận và chỉ số (PartCatalog), bản cấp 2 và hệ (Families)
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
    Art.cs               Tìm hình theo tên file, giấy nền, tô màu giấy
    ArtLibrary.cs        Kiểu của Resources/ArtLibrary.asset
  Art/                   Hình gốc PNG. Thêm hay thay hình ở đây
  Editor/ArtImporter.cs  Tách nền giấy lúc nhập hình, tự ghi Resources/ArtLibrary.asset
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
- **Đổi luật** thì thêm hoặc sửa bài kiểm tra trong `Tests/`. Chạy ở Window > General > Test Runner > EditMode.
- Code C# tương thích C# 9 và .NET Standard 2.1. Tên trong code là tiếng Anh, chữ hiển thị và chú thích là tiếng Việt có dấu, lưu UTF-8.
- Không sửa tay các file `.csproj`, `.slnx`, `.meta`, và không đụng vào `Library/`, `Temp/`, `Logs/`.

## Hình vẽ

- Thả PNG vào đúng thư mục trong `Art/` với đúng tên thì game tự nhận, không cần sửa code. Thiếu hình thì game vẽ mảnh màu như cũ.
- Hình bộ phận trùng tên với mã trong `Parts.cs`, ví dụ `head_dog`. Hình địch theo bảng trong `Art.cs`.
- Còn thiếu: `head_hooded`, `head_wolf`, `head_doctor`, `torso_beast`, `torso_soldier`, `torso_rotting`, `arm_rot`, `arm_hook`, `arm_digger`, `leg_centipede`, `leg_spring`, `gene_split`, `gene_parasite`, `gene_hybrid`, `gene_unstable`, `gene_two_brains`, `gene_two_torsos`, `gene_four_legs`, `arm_saw`, `brain_hound`, `brain_butcher`, `brain_hunter`, `brain_soldier`, `brain_avenger`, `mutant_sawyer`, `mutant_skull_chewer`, `mutant_gnaw_dog`, `mutant_brain_sucker`, `mutant_injector`, `boss_morgue_director`, `boss_pack_leader`, `boss_armored_truck`, `boss_releaser`, `boss_failed_superhuman`, `boss_scientist`. Đệ trong trận cuối dùng chung hình với trùm của nó.
- Bộ phận cấp 2 dùng chung hình với cấp 1.
- Hình bộ phận và địch phải là nét mực đậm trên nền giấy sáng, hình vuông. Lúc nhập, phần sáng thành trong suốt và hình được cắt sát. File gốc không bị sửa.
- Địch quay mặt sang trái. Tay thì đầu bị cắt ở bên trái, bàn tay ở bên phải. Riêng Tay vuốt đang vẽ ngược nên code lật lại.
- Mảnh có nền giấy thì tô bằng `Paint`, đừng gán `image.color`.
- `Resources/ArtLibrary.asset` do code tự ghi, đừng sửa tay, nhưng phải commit cùng `Art/` và các file `.meta`.

## Luật trận dễ làm sai

- Hai bên thay phiên từng con, người chơi đi trước, từ trên xuống, hàng trước rồi hàng sau.
- Con chỉ có đầu theo điều kiện (chó, y tá, nát, trùm đầu, sói, bác sĩ) không có lượt thường.
- Con chết được gỡ khỏi sân trước, rồi mới chạy hiệu ứng "khi đồng đội chết".
- Khi một zombie của người chơi chết, chạy theo thứ tự: Giám đốc nhà xác hồi máu, Ngòi nổ, Tang lễ, rồi Nhịp đập hoặc Dậy lần nữa. Xong mới tới con "khi đồng đội chết" và mới xét thắng thua. Con sống lại vẫn tính là đã chết. Thân phân hủy chạy trước Ngòi nổ. Zombie mồi (Phân đôi, Đại đói, Tay đào mộ) chỉ được gọi ra khi mọi con chết đã xử lý xong.
- Máu và sát thương đã cộng khả năng thì lấy qua `AbilitySet.MaxHpOf` và `AbilitySet.Boost`, đừng cộng lại ở giao diện.
- Cuối vòng chạy theo thứ tự: hồi máu, tự mất máu (trùm, Tay thối, Bom dịch hạch, Ký sinh), hệ Thối rữa, gọi thêm địch hoặc khâu lại đệ (vòng 3, 6, 9), dụng cụ của Nhà khoa học (mỗi 3 vòng), rồi mất máu từ vòng 11.
- Độ bền: Đầu thường, Tay cào, Chân cột là 3, Đầu, Tay, Chân khác là 2, Não là 1. Thân và Gen không mòn. Trúng đòn của địch đột biến thì phần bị nhắm mất 2, Dao mổ trừ 1 ở mọi phần. Zombie chết trong trận thì hết trận mất thêm 1 ở một phần ngẫu nhiên. Về 0 thì hỏng nhưng vẫn còn trên zombie, vá 1 Thịt được 1 độ bền. Đòn bị né hoặc bị chặn thì không làm mòn.
- Mất Đầu thì ra đòn khi đến lượt vào mục tiêu ngẫu nhiên, mất Tay thì cắn 1 sát thương, mất Chân thì đi cuối vòng từ vòng sau, mất Não thì đánh theo Tay. Có hai cái cùng loại thì cái mọc thêm bị trước.
- Lính tiêm tắt 1 gen và Vaccine vô hiệu Đầu tới hết trận, cả hai không trừ độ bền.
- `Battle` không được sửa zombie của người chơi. Nó ghi vào `Fighter.Worn`, còn `Run.Fight` mới trừ độ bền thật. Vẽ lá bài trong trận thì dùng `Fighter.Build`, đừng dùng bầy hiện tại.
- Đánh ngẫu nhiên (mất Đầu, gen Hai đầu) thắng Não. Não không đổi mục tiêu của đòn hồi máu. Não không tìm được ai thì đánh theo Tay.
- Hệ đếm lúc vào trận trên cả bầy, đủ 3 thì có thưởng, bộ phận hỏng không tính.
- Xe bọc thép giảm 2 sát thương mỗi đòn, có thể còn 0. Bầy chỉ có đòn 2 sát thương thì không hạ được nó.
- Mỗi con kích hoạt tối đa 5 lần mỗi vòng.
- Gen Hai thân: con đó chiếm cả ô trước và ô sau, trúng cả đòn hàng trước lẫn đòn hàng sau. `Run.IsBlocked` cho biết ô bị chiếm.
- Thân lính chỉ đỡ đòn đánh, không nhận thay đòn hồi máu.
- Từ vòng 11 mọi con mất máu tăng dần. Hai bên cùng chết hết tính là thua.
- Máu tối đa: cộng Thân và Chân, nhân đôi nếu Khổng lồ, rồi trừ 2 nếu Đa chi (tối thiểu 1).

## Đã có

- Đủ bộ phận theo GDD: 8 đầu (thường, chó, y tá, lính, nát, trùm đầu, sói, bác sĩ), 8 thân (gầy, thường, béo, cảnh sát, y tế, thú, lính, phân hủy), 9 tay (cào, bom, súng, kim tiêm, vuốt, cưa, thối, móc, đào mộ), 5 chân (chó, nhện, cột, rết, lò xo), 10 gen (Hai đầu, Đa chi, Khổng lồ, Phân đôi, Ký sinh, Lai tạp, Bất ổn, Hai não, Hai thân, Bốn chân), 5 não (chó săn, đồ tể, thợ săn, lính, báo thù). Não bán từ sau trùm đầu tiên, Tay cưa chỉ rơi ra từ Lính cưa.
- Độ bền và vá, 4 hệ (Thối rữa, Quân đội, Y tế, Thú hoang), ghép 3 bộ phận giống nhau trong kho thành cấp 2.
- Một run gồm 12 trận, chia 3 chặng, trùm ở trận 4, 8 và 12. Thua 3 trận là hết run, thua trùm thì đánh lại trùm đó.
- Trùm chặng 1: Cảnh sát trưởng, Giám đốc nhà xác, Con đầu đàn. Chặng 2: Xe bọc thép, Kẻ thả mẫu, Siêu nhân thất bại. Chặng 3: Nhà khoa học mang Vaccine, Khí hoặc Dao mổ. Run đầu trùm cố định, các run sau không gặp lại trùm chặng 1 và 2 của run trước.
- Trước mỗi trận thường chọn 1 trong 2 điểm đến. Từ trận 3 có một điểm khó, nhặt nhiều hơn và có lọ gen.
- Địch đột biến từ chặng 2: Lính cưa phá Tay, Kẻ nhai sọ phá Đầu, Chó gặm phá Chân, Kẻ hút não phá Não, Lính tiêm tắt Gen. Thắng thì nhặt thêm 1 món.
- Cửa hàng 10 Thịt mỗi trận, đổi hàng, mua zombie cơ bản. Nhặt bộ phận sau trận thắng.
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
- ADN: thắng một trận được 1, hạ trùm được 3. Dùng trong sổ để mở khóa 21 bộ phận, từ run sau mới có. Mở rồi thì giữ mãi. Tiến trình lưu từ trước khi có ADN được giữ mọi món từng có (`Profile.Prepare`).
- Sổ khâu xác: trang Mảnh ẩn và 6 trang bộ phận. Món chưa mở khóa là bóng đen, vẫn cho xem tác dụng, kèm giá ADN. Bộ phận mới trong `PartCatalog.All` tự vào sổ, địch mới có đồ rơi thì thêm vào `Codex.Droppers`.

## Chưa có

Bước tiếp theo: cấp khó, chờ Phát nói. Phát chưa chơi thử nên các con số mới chỉ cân bằng bằng bot.

Các hình còn thiếu ghi ở mục Hình vẽ.

## Những chỗ code tự chọn, Phát chưa chốt

- Địch thường có thêm 5 máu ở chặng 2 và 14 máu ở chặng 3. Ở trận cuối, Nhà khoa học, hai đệ và địch được gọi thêm có thêm 30 máu. GDD không có luật này, thêm vào vì thiếu nó thì quá dễ.
- Bộ có sẵn từ đầu và 21 món phải mở khóa. Giá 4 ADN, gen 6 ADN. Mở hết cần 98 ADN, khoảng 5 tới 6 run thắng. GDD nói ADN mở cả khả năng, nhưng Phát mới chốt phần bộ phận nên 11 thẻ khả năng vẫn có sẵn hết.
- Đánh lại trận cuối để xem kết kia thì không được ADN lần nữa.
- Ghép cấp là một nút bấm, không tự ghép. Chỉ ghép những bản nằm trong kho, bản mòn nhất dùng trước, bản cấp 2 ra còn mới. Tay vuốt cấp 2 cào thêm 1 lần, tay khác mạnh thêm 1.
- Tay cưa làm yếu cộng dồn, nhưng đòn của địch thấp nhất còn 1. Tay cưa có 2 độ bền và không thuộc hệ nào.
- Bác sĩ điên giới hạn 3 zombie và Võ sĩ 5 zombie, tính theo số con chứ không khóa ô. Zombie cơ bản của Bác sĩ điên có sẵn hai Tay cào.
- Nhà khoa học trận cuối rút máu của đệ còn nhiều máu nhất.
- Tháo bộ phận tự do, không hỏng gì. GDD còn để mở câu hỏi này.
- Tháo khéo theo GDD là tháo một zombie mà không hỏng phần nào. Vì đang cho tháo tự do nên code đổi thành: mỗi trận, một zombie đã chết không bị mòn bộ phận nào. Phát chốt luật tháo thì xem lại.
- Nội dung, giá và tỉ lệ của 10 sự kiện. GDD chỉ có một ví dụ là hy sinh một zombie để lấy một bộ phận cấp 2.
- Không hy sinh được con cuối cùng, vì phải còn ít nhất một con để đánh trận sắp tới.
- Tay móc kéo địch lên ô trống hàng trước, hết ô trống thì đổi chỗ với con đứng trước nó.
- Tay đào mộ cấp 2 gọi mồi 3 máu. Zombie mồi tính vào giới hạn số zombie của cơ thể khởi đầu.
- Bất ổn chỉ đổi Đầu chính, và Đầu đổi ra luôn là loại khác. Đầu đã hỏng thì không đổi.
- Bốn chân có cả chân nhanh lẫn chân chậm thì đi như thường.
- Thần kinh chung chọn con cùng hàng ở ô sát trên, không có thì ô sát dưới.
- Đòn yếu đi vì Phân đôi hay Hai não thì thấp nhất còn 1, và không ảnh hưởng đòn hồi máu.
- Đội hình và quân số địch từng trận. Chỉ số từng con lấy theo GDD.
- Khổng lồ gắn Chân chó vẫn hành động cuối vòng.
- Tay kim tiêm chỉ hồi cho đồng đội đang mất máu, không tự hồi cho mình.
