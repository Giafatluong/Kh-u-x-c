# Việc 03: xác rách, chết lần nữa thì mất bộ phận

Giao cho: Codex. Ngày viết: 31/12/2026. Người giao: Phát, file do Claude viết.

**Chỉ bắt đầu khi việc `02-mau-goc.md` đã xong và Claude đã kiểm tra xong.** Trả lời Phát bằng tiếng Việt, ngắn gọn.

## Mục tiêu

Zombie chết phải để lại hậu quả, nhưng người chơi luôn có cách chữa. Chết lần đầu thì xác bị rách. Để rách mà chết tiếp thì mất hẳn một bộ phận. Trả Thịt khâu lại Thân thì hết rách.

Ví dụ: Lính súng có gen Khổng lồ chết ở trận 5, Thân của nó rách. Trước trận 6 bạn trả 1 Thịt khâu lại thì mọi thứ như cũ. Không khâu mà nó lại chết ở trận 6 thì nó mất hẳn một món, có thể là gen Khổng lồ.

## Cách làm: Thân có độ bền

Hiện nay Thân không có độ bền. Đổi thành mọi Thân có `Durability = 2`: 2 là lành, 1 là rách. Dùng lại độ bền có sẵn thì lưu run, kho, ghép cấp, bán lại, nút Vá và các mũi chỉ trên lá bài đều chạy theo mà không cần trạng thái mới. Vết rách đi theo Thân, nên tháo ra khâu lại không làm mất vết rách.

## Đọc trước

1. `AGENTS.md`, mục "Luật trận dễ làm sai".
2. `Scripts/Core/ZombieBuild.cs`: `Wear`, `Repair`, `Works`, `Unsew`.
3. `Scripts/Core/Run.cs`: `WearParts`, `CanRepair`, `Repair`, `CanSell`, và phần máu của việc 02.
4. `Scripts/Core/RunEvents.cs`: `Electrify` và `Mend`. `Scripts/Core/RunSave.cs`: chỗ mở kho và bầy.
5. `Scripts/Game/GameController.cs`: `DrawDurability`, `DrawSewnPart`.

Các đường dẫn `Scripts/` và `Tests/` nằm trong `Assets/KeKhauXac/`.

## Luật

- Áp dụng cho zombie nằm chết khi hết trận, dù thắng hay thua. Dùng đúng cách xét của việc 02: bỏ qua zombie mồi được gọi ra, con sống lại còn đứng khi hết trận, và con mà mọi Thân đều là Thân gầy.
- Thân đang lành (2): còn 1, tức là rách.
- Thân đang rách (1): vẫn là 1, và con đó mất hẳn một bộ phận ngẫu nhiên. Chưa khâu lại thì lần chết sau lại mất tiếp.
- Độ bền của Thân không bao giờ xuống 0. Thân không bao giờ hỏng, máu và tài của Thân rách vẫn đủ như Thân lành.
- Luật cũ vẫn chạy trước: con đã chết mòn thêm 1 độ bền ở một bộ phận ngẫu nhiên. Bộ phận ngẫu nhiên này không được là Thân.
- Ngoài luật chết ra, không gì làm Thân mòn: `ZombieBuild.Wear` phải bỏ qua ô Thân, để sự kiện Trạm điện (`Electrify`) không làm rách Thân. Làm rách bằng một hàm riêng, ví dụ `Tear()`. Con có gen Hai thân thì chỉ xét Thân chính.
- Khâu lại Thân dùng nút Vá có sẵn: 1 Thịt, Y tá trực đêm và lượt vá miễn phí cũng dùng được.
- Tháo khéo (Tay trái): con được tha thì không mòn, không rách và không mất bộ phận.

**Mất bộ phận nào**

- Bốc ngẫu nhiên đều nhau trong mọi ô đang có bộ phận, trừ các ô Thân. Bộ phận đã hỏng cũng có thể bị bốc trúng. Chỉ dùng `random.Next(max)`.
- Bộ phận bị bốc trúng biến mất hẳn, không về kho. Mất gen làm rời thêm bộ phận khác (như Đa chi giữ Tay thứ hai) thì những món rời theo đó về kho.
- Mất ô Đầu chính thì được khâu tạm một Đầu thường, mất ô Tay chính thì được khâu tạm một Tay cào, cả hai chỉ còn 1 độ bền. Nhờ vậy zombie không bao giờ thiếu phần bắt buộc và người chơi không bị kẹt ở bàn khâu.

**Các luật khác bị ảnh hưởng**

- `CanSell`: Thân rách vẫn bán được. Gen vẫn không bán được.
- Bản lưu cũ có Thân với độ bền 0. Khi mở, Thân nào có độ bền 0 thì đặt thành 2, cả trong kho lẫn trên zombie. Không tăng `CurrentVersion`.
- Zombie mồi và mọi zombie dựng sẵn có Thân lành.

## Phần giao diện

- Ô Thân trên lá bài lớn có hai mũi chỉ như các bộ phận khác, và có nút Vá khi rách. Ô này chỉ cao 112 và có câu mô tả ở dưới cùng, nên chữ, mũi chỉ và nút không được đè lên nhau. Khi rách có thể ẩn câu mô tả của Thân để lấy chỗ cho nút.
- Lá bài nhỏ của con có Thân rách phải nhìn ra được ngay ở bàn khâu: thêm nhãn nhỏ chữ "Rách" màu `Ui.Thread` trên lá bài, không che mặt và thanh máu.
- Màn sau trận nói rõ ai rách và ai mất gì, ví dụ "Zombie cào bị rách, khâu lại kẻo lần sau mất bộ phận." và "Lính súng mất hẳn Khổng lồ." Dùng chung cách của `WearNotes`.
- Không vẽ hình mới.

## Bài kiểm tra

Tạo `Tests/TornTests.cs`. Cần có đủ:

1. Chết một lần thì Thân còn 1, không mất bộ phận nào.
2. Chết khi đang rách thì mất đúng một bộ phận, không có trong kho, Thân vẫn còn 1.
3. Vá Thân rồi chết thì chỉ rách lại, không mất bộ phận.
4. Mất Đầu hay Tay chính thì có Đầu thường hay Tay cào còn 1 độ bền, zombie vẫn đủ phần để ra trận. Thử nhiều seed.
5. Mất gen Đa chi thì Tay thứ hai về kho.
6. Thân gầy, zombie mồi và con sống lại còn đứng thì không rách.
7. Sự kiện Trạm điện, Dao mổ và Kẻ phun axit không làm rách Thân.
8. Tháo Thân rách sang con khác thì vẫn rách. Thân rách bán được 1 Thịt.
9. Thân rách vẫn đủ máu, đủ tài và vẫn tính vào combo.
10. Lưu rồi mở lại giữ vết rách. Bản lưu cũ có Thân độ bền 0 mở ra là Thân lành.
11. Tháo khéo tha đúng một con.

`SellTests.cs` có một bài giả định Thân có độ bền 0, sửa lại cho đúng luật mới. Các bài cũ khác cũng vậy: chỉ sửa khi luật mới làm nó sai, và giữ nguyên ý định của bài.

## Tài liệu

- `Docs/GDD.md`: câu "Zombie chết trong trận sẽ sống lại sau trận...", mục "Độ bền" (câu "Thân dùng máu"), và dòng "Khác bản gốc" ở đầu file.
- `AGENTS.md`: mọi chỗ ghi "Thân và Gen không mòn", thêm luật xác rách vào "Luật trận dễ làm sai", và ghi các con số là Claude đề xuất, Phát chưa chốt.

## Được sửa những file nào

- `Scripts/Core/`: `Parts.cs` (chỉ độ bền của Thân), `ZombieBuild.cs`, `Run.cs`, `RunSave.cs`, `RunEvents.cs`
- `Scripts/Game/`: các file `GameController*.cs`, `CardView.cs`
- `Tests/`, `Docs/GDD.md`, `AGENTS.md`

`Battle.cs` không cần sửa: danh sách ô bị mòn trong trận (`BreakOrder`) vốn không có Thân. Thấy cần sửa file khác thì dừng lại và hỏi Phát.

## Không được đụng, tự kiểm tra, khi xong

Theo đúng ba mục cùng tên trong `02-mau-goc.md`. Số bài kiểm tra trước việc này là số bài sau khi xong việc 02.
