# Việc 01: bán lại bộ phận thừa lấy Thịt

Giao cho: Codex. Ngày giao: 31/12/2026. Người giao: Phát, file do Claude viết.

Bình thường code trong `Assets/KeKhauXac/` do Claude lo (xem `AGENTS.md`). Riêng việc này Phát giao cho Codex, nên trong lúc làm việc này Codex được sửa các file liệt kê ở dưới. Trả lời Phát bằng tiếng Việt, ngắn gọn.

## Mục tiêu

Ở bàn khâu, người chơi kéo một bộ phận từ kho thả vào ô "Bán lại" trong khung cửa hàng để đổi lấy 1 Thịt. Hiện nay bộ phận thừa nằm mãi trong kho, không dùng được vào việc gì ngoài ghép cấp.

Ví dụ: còn 2 Thịt và trong kho có một Tay cào thừa. Bán Tay cào được 1 Thịt, thành 3 Thịt, đủ mua một Tay bom.

## Đọc trước

1. `AGENTS.md`, nhất là mục "Quy tắc khi sửa code".
2. `Docs/UI.md`, mục "Luật chung" và "Bàn khâu".
3. `Scripts/Core/Run.cs`: lớp `RunRules`, và các mục "Kho và khâu", "Ghép cấp", "Cửa hàng" của `Run`.
4. `Scripts/Game/GameController.cs`: `DrawShop`, `DrawStashTile`, và chỗ gắn `DropZone` cho ô khâu.
5. `Scripts/Game/Ui.cs`: `DragSource`, `DropZone`. `Scripts/Game/Feel.cs`: `Tile`, `OnlyDrops`.

Các đường dẫn `Scripts/` và `Tests/` nằm trong `Assets/KeKhauXac/`.

## Luật

Các con số là tạm tính, Phát có thể đổi sau.

- Bán một bộ phận trong kho được 1 Thịt, loại nào cũng vậy, kể cả Não và bản cấp 2. Đặt con số này thành hằng `SellPrice` trong `RunRules`.
- Mỗi lần thả bán đúng một bản, đúng bản đang kéo. Kho có một Tay bom còn mới và một Tay bom mòn, kéo bản mòn thì bản mòn mất đi, bản mới còn nguyên.
- Bộ phận đã mòn nhưng chưa hỏng vẫn bán được 1 Thịt.
- Bộ phận đã hỏng (độ bền về 0) không bán được.
- Gen không bán được.
- Chỉ bán được ở bàn khâu, tức `Phase == RunPhase.Sewing`.
- Chỉ bán đồ trong kho. Bộ phận đang khâu trên zombie phải tháo ra trước, không bán thẳng từ zombie, không bán cả zombie.
- Thịt có được từ việc bán dùng như Thịt thường: có thể vượt quá 10, và không giữ sang trận sau. Phần này game đã tự lo.
- Bán xong không mua lại được, và món đã bán không hiện ra trong cửa hàng.

**Chỗ dễ sai:** Thân và Gen không có độ bền, nên `Durability` của chúng luôn là 0 dù còn mới. Đừng coi chúng là đã hỏng. Đã hỏng nghĩa là `Part.Durability > 0` mà `Durability == 0`.

## Phần Core

Trong `Run.cs`, thêm vào mục "Cửa hàng":

- `public bool CanSell(Piece piece)`
- `public bool Sell(Piece piece)`: trả về `false` và không đổi gì nếu không bán được. Theo đúng kiểu của `CanBuy` và `Buy`. Dùng lại `CountOf` và `TakeFromStash` có sẵn.

Không dùng số ngẫu nhiên. Không cần thêm trường nào vào `Run` hay `RunSave`, vì kho và Thịt đã được lưu sẵn.

## Phần giao diện

Khung cửa hàng đã chật, nên thu hai nút bên phải lại để lấy chỗ. Tọa độ theo khung 1920x1080, tất cả ở y 744, cao 104:

| Vùng | x | Rộng |
|---|---|---|
| Nút Zombie cơ bản | 1310 | 186 |
| Nút Đổi hàng | 1506 | 186 |
| Ô Bán lại | 1702 | 186 |

- Ô Bán lại là một `Ui.Panel` màu `Ui.EmptySlot`, có chữ "Bán lại" và dòng nhỏ "Kéo đồ trong kho vào đây: 1 Thịt". Lấy số từ `RunRules.SellPrice`, đừng viết cứng.
- Gắn `DropZone`: `Accepts` chỉ nhận `Piece` mà `run.CanSell` đồng ý, `Dropped` gọi `run.Sell`. Kéo lá bài zombie thì payload là `int`, ô này không nhận.
- Gắn `Feel.Tile` với `OnlyDrops = true`, để ô chỉ sáng lên khi có món bán được đang được kéo tới.
- Bán được thì phát `Sounds.Play(Sound.Buy)` rồi gọi `ShowSewing()` để vẽ lại. Không thêm âm thanh mới.
- Thả món không bán được vào ô thì không mất gì, và ghi lý do vào `hintLine`: "Gen không bán được." hoặc "Bộ phận đã hỏng thì không bán được."
- Bấm vào món trong kho vẫn là khâu như cũ. Không thêm cách bán bằng một lần bấm, vì dễ bán nhầm.
- Chữ trên hai nút bị thu nhỏ phải đọc được đủ, không tràn ra ngoài.

## Bài kiểm tra

Tạo file `Tests/SellTests.cs`, không gian tên `KeKhauXac.Tests`, dùng NUnit như các file bên cạnh. Trong `SewingTests.cs` có hàm `Give` đưa một bộ phận bất kỳ vào kho, chép cách đó sang. Cần có đủ:

1. Bán một món thì Thịt tăng đúng `SellPrice` và số bản trong kho giảm 1.
2. Có bản mới và bản mòn cùng loại, bán bản mòn thì bản mới còn nguyên.
3. Bán được Thân còn mới, dù `Durability` của nó là 0.
4. Không bán được món đã hỏng, và Thịt với kho không đổi.
5. Không bán được gen, và Thịt với kho không đổi.
6. Không bán được món không có trong kho.
7. Không bán được khi không ở bàn khâu, ví dụ lúc đang chọn đường.

Thịt đầu trận có thể khác 10 tùy cơ thể và sự kiện, nên so với số Thịt ngay trước khi bán.

## Tài liệu

- `Docs/GDD.md`, bảng "Giá" ở mục 6: thêm dòng "Bán lại một bộ phận trong kho" với giá "nhận 1", và một câu ghi rằng gen và bộ phận đã hỏng không bán được. Thêm việc bán lại đồ vào dòng "Khác bản gốc" ở đầu file.
- `Docs/ui/khung.mjs`: sửa số đo của "Nút Zombie cơ bản" và "Nút Đổi hàng", thêm "Ô Bán lại". Rồi chạy `node Docs/ui/khung.mjs` ở gốc dự án, nó tự ghi lại bảng trong `Docs/UI.md` và báo nếu có vùng đè nhau. Đừng sửa tay các bảng đó.
- `AGENTS.md`, mục "Đã có", dòng về cửa hàng: thêm một câu về bán lại.

## Được sửa những file nào

- `Assets/KeKhauXac/Scripts/Core/Run.cs`
- `Assets/KeKhauXac/Scripts/Game/GameController.cs`
- `Assets/KeKhauXac/Tests/SellTests.cs` (file mới)
- `Docs/GDD.md`, `Docs/ui/khung.mjs`, `AGENTS.md`, và những file mà `khung.mjs` tự ghi ra

Thấy cần sửa file khác thì dừng lại và hỏi Phát.

## Không được đụng

- Git: không commit, không tạo nhánh, không sửa `.gitignore`. Antigravity lo phần này.
- `Library/`, `Temp/`, `Logs/`, các file `.csproj`, `.slnx`, `.meta`, và `Resources/ArtLibrary.asset`. Unity tự tạo file `.meta` cho file mới.
- Hình trong `Art/` và `ArtSource/`.
- Giá mua, số Thịt mỗi trận, địch, và mọi luật khác. Không dọn dẹp hay viết lại code không liên quan.
- Không đóng Unity của Phát, và không mở thêm Unity trên cùng dự án này.
- File tiến trình của Phát, `tien-trinh.json`.

Code là C# 9. Tên trong code bằng tiếng Anh, chữ hiển thị và chú thích bằng tiếng Việt có dấu, lưu UTF-8 không BOM.

## Tự kiểm tra

1. Biên dịch thử, không cần đóng Unity. Cả ba dòng phải báo đạt:

   ```
   powershell -ExecutionPolicy Bypass -File Docs/giao-viec/bien-dich-thu.ps1
   ```

2. Nhờ Phát quay lại Unity, mở Window > General > Test Runner > EditMode, bấm Run All. Trước việc này có 168 bài và đều đạt. Sau việc này phải có thêm các bài mới, và không bài cũ nào hỏng.
3. Nhờ Phát bấm Play, vào bàn khâu và thử: kéo một Tay từ kho vào ô Bán lại thì Thịt tăng 1, kéo một lá bài zombie vào thì không có gì xảy ra, bấm vào món trong kho thì vẫn khâu.

Chưa chạy được bước nào thì nói rõ là chưa chạy, đừng ghi là đã đạt.

## Khi xong

Báo cho Phát: đã sửa những file nào, bước kiểm tra nào đã chạy và kết quả ra sao, chỗ nào làm khác với file này và vì sao. Sau đó Claude sẽ đọc lại phần code.
