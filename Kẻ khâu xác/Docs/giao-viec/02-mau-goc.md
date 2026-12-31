# Việc 02: Máu gốc

Giao cho: Codex. Ngày giao: 31/12/2026. Người giao: Phát, file do Claude viết.

Đây là phần đầu của hai phần. Phần sau là `03-xac-rach.md`, **chưa làm phần đó trong lần này**. Xong phần này game phải chạy và chơi được trọn một run.

Trong lúc làm việc này Codex được sửa các file liệt kê ở dưới. Trả lời Phát bằng tiếng Việt, ngắn gọn.

## Mục tiêu

Nhân vật chính là dòng máu, nên máu thay cho luật "thua 3 trận là hết run". Máu quyết định nuôi được bao nhiêu zombie, và zombie chết thì mất máu. Thắng đẹp và thắng chật vật phải khác nhau.

Ví dụ: đang có 10 máu, nuôi 6 con. Thắng một trận thường nhưng chết 3 con thì mất 3 máu, thắng được thêm 1, còn 8 máu. Trận sau chỉ nuôi được 5 con, phải tháo bớt 1 con.

## Đọc trước

1. `AGENTS.md`, nhất là "Quy tắc khi sửa code" và "Luật trận dễ làm sai".
2. `Docs/UI.md`, mục "Luật chung" và "Bàn khâu".
3. `Scripts/Core/Run.cs`: `RunRules`, `HasRoom`, `FightProblem`, `Fight`, `AfterWin`, `AfterLoss`, `BeginFinal`, `AbilityPool`.
4. `Scripts/Core/RunSave.cs`, `Scripts/Core/Bodies.cs`, và chỗ hy sinh zombie trong `Scripts/Core/RunEvents.cs` (dùng `heartZombie` và `EmptyZombie`).
5. `Scripts/Game/`: tìm mọi chỗ dùng `Losses` và `MaxLosses`.

Các đường dẫn `Scripts/` và `Tests/` nằm trong `Assets/KeKhauXac/`.

## Luật

Con số là tạm tính, đã đo thử bằng bot. Đặt hết thành hằng trong `RunRules`, trừ mức máu tối đa riêng của cơ thể.

**Có bao nhiêu máu**

- Đầu run có 10 máu, tối đa 12.
- Bác sĩ điên chỉ có tối đa 6 máu và bắt đầu với 6, vì bầy của nó chỉ có 3 con nên ít bị máu giới hạn. Thêm trường `MaxBlood` vào `BodyDef`, mặc định 12. Máu đầu run là số nhỏ hơn giữa 10 và `MaxBlood`. Ghi luật này vào `Rule` của Bác sĩ điên.

**Máu nuôi được mấy con**

| Máu | Số zombie tối đa |
|---|---|
| 10 trở lên | 6 |
| 7 tới 9 | 5 |
| 4 tới 6 | 4 |
| 1 tới 3 | 3 |

- Giới hạn của cơ thể vẫn còn, lấy số nhỏ hơn. Võ sĩ có 12 máu vẫn chỉ được 5 con.
- Giới hạn này áp dụng khi khâu con mới, khi mua zombie cơ bản và khi vào trận.
- Bầy đang đông hơn mức máu nuôi được thì không vào trận được. `FightProblem` trả về câu như "Máu chỉ nuôi được 5 con, hãy tháo bớt 1 con."
- Không tự tháo zombie của người chơi. Người chơi tự chọn con nào.
- Zombie mồi được gọi ra trong trận không cần máu nuôi. `BattleOptions.MaxZombies` giữ nguyên là `Body.MaxZombies`.

**Sau một trận thắng**

- Mỗi zombie nằm chết khi hết trận làm mất 1 máu. Con đã chết nhưng sống lại và còn đứng khi hết trận (thẻ Dậy lần nữa, Trái tim) thì không mất.
- Không tính zombie mồi được gọi ra (`Summoned`), và không tính con mà mọi Thân của nó đều là Thân gầy, kể cả bản cấp 2. Nhờ vậy lối chơi thí mồi vẫn dùng được.
- Mất máu vì zombie chết không bao giờ làm máu xuống dưới 1. Thắng trận thì không thể hết run.
- Trừ xong mới cộng: thắng trận thường được 1 máu, trận có địch đột biến (`Encounter.HasMutant`) được 2, hạ trùm thì máu đầy lại. Không vượt quá mức tối đa.

**Sau một trận thua**

- Mất 3 máu, không trừ thêm theo số con chết.
- Còn máu thì như bây giờ: thua trận thường đi tiếp tay trắng, thua trùm đánh lại trùm đó.
- Hết máu thì hết run (`RunPhase.Lost`). Bỏ `MaxLosses` và `PactMaxLosses`. Giữ `Losses` để đếm số trận thua, vì màn hết run và thẻ Khế ước máu còn dùng.
- Thua trận cuối (`IsFinal`) giữ nguyên luật cũ: vẫn là thắng run.

**Khế ước máu**

- Thua một trận mất 5 máu thay vì 3. Phần thêm Thịt và điều kiện xuất hiện (chưa thua trận nào) giữ nguyên.
- Sửa câu mô tả cả hai cấp, ví dụ "Thêm 5 Thịt mỗi trận, nhưng thua một trận mất 5 máu".

**Tháo cả con**

- Thêm `Run.Dismantle(int index)`: chỉ dùng ở bàn khâu, đưa mọi bộ phận của con đó về kho với đúng độ bền đang có, rồi để ô trống. Không mất gì, vì hiện nay tháo bộ phận là tự do.
- Con bị tháo đang mang Nhịp đập thì bỏ Nhịp đập, làm như chỗ hy sinh zombie trong `RunEvents.cs`.

**Lưu run**

- Thêm `Blood` vào `RunSave`, lưu và mở cả hai chiều.
- Run lưu từ bản trước không có trường này, nên mở lên sẽ là 0. Gặp 0 thì đặt máu bằng máu đầu run trừ 3 cho mỗi trận đã thua, thấp nhất là 1. Không tăng `CurrentVersion`, để Phát không mất run đang chơi dở.

## Phần giao diện

- Dòng trên cùng của bàn khâu: thay "Thua x/3" bằng "Máu 8/12". Ở màn chọn đường cũng thay như vậy.
- Ô trống khi bầy đã đầy: nếu do máu thì ghi "Máu chỉ nuôi\nđược 5 con", nếu do cơ thể thì giữ câu cũ.
- Nút "Tháo cả con" nằm trong lá bài lớn, góc trên bên phải: x 1150, y 84, cỡ 112 x 30, màu `Ui.EmptySlot`. Chỉ hiện khi ô đang chọn có zombie. Bấm thì phát `Sound.Rip` rồi vẽ lại.
- Màn sau trận: thêm một dòng nói rõ máu đổi thế nào và vì sao, vì trụ cột của game là luôn hiểu vì sao thua. Ví dụ thắng: "Máu 10 còn 8: mất 3 vì Zombie cào, Chó cào, Lính súng chết, được 1 vì thắng." Ví dụ thua: "Máu 8 còn 5: thua trận mất 3." Câu này do `Run` dựng ra, theo cách `WearNotes` đang làm. Nó thay cho câu "Đã thua x/3 trận", nhưng giữ phần "Bạn phải đánh lại trùm này" và "Bạn đi tiếp nhưng không nhặt được gì".
- Màn hết run khi thua: nói là đã cạn máu.
- Không vẽ hình mới, chỉ dùng chữ.

## Bài kiểm tra

Tạo `Tests/BloodTests.cs`, không gian tên `KeKhauXac.Tests`. `RunTests.cs` có sẵn cách dựng bầy rất mạnh và rất yếu, chép cách đó sang. Cần có đủ:

1. Bảng máu ra số zombie, đúng ở các mốc 1, 3, 4, 6, 7, 9, 10, 12.
2. Võ sĩ có 12 máu vẫn chỉ được 5 con. Bác sĩ điên bắt đầu với 6 máu, tối đa 6.
3. Bầy đông hơn mức cho phép thì `FightProblem` khác null, tháo bớt một con thì vào trận được.
4. Thắng mà có con chết thì mất đúng số máu, rồi mới cộng thưởng.
5. Con Thân gầy và zombie mồi chết thì không mất máu.
6. Con sống lại và còn đứng khi hết trận thì không mất máu.
7. Đang có 1 máu, thắng nhưng chết nhiều con: vẫn còn máu và run đi tiếp.
8. Trận có đột biến được 2 máu, hạ trùm thì đầy máu, không vượt quá tối đa.
9. Thua mất 3 máu, có Khế ước máu thì mất 5, hết máu thì `RunPhase.Lost`.
10. Tháo cả con: mọi bộ phận về kho với đúng độ bền, ô trống, Nhịp đập bị bỏ.
11. Lưu rồi mở lại giữ đúng số máu. Bản lưu cũ có `Blood` bằng 0 và 1 trận thua thì mở ra 7 máu.

Muốn dựng kết quả trận cho ca 4 tới 6 mà không phụ thuộc may rủi thì tách phần tính máu thành một hàm nhận `BattleReport`. `SewingTests.cs` có chỗ sửa `report.Fighters` để thử, làm theo cách đó được.

Các bài cũ dựa vào luật thua 3 trận (trong `RunTests.cs` và `NewPartTests.cs`) thì sửa cho đúng luật mới, giữ nguyên ý định của bài. Bài nào hỏng vì lý do khác thì tìm nguyên nhân trong code, đừng sửa bài cho qua.

## Tài liệu

- `Docs/GDD.md`: sửa các câu về "Thua 3 trận là hết run", bảng cơ thể khởi đầu (Bác sĩ điên), bảng thẻ (Khế ước máu), và thêm một mục ngắn "Máu gốc" trong phần kinh tế, có bảng máu ra số zombie. Ghi thêm vào dòng "Khác bản gốc" ở đầu file.
- `AGENTS.md`: cập nhật mục "Đã có" và "Luật trận dễ làm sai". Trong "Những chỗ code tự chọn" ghi rằng mọi con số về máu là Claude đề xuất, Phát chưa chốt.
- `Docs/ui/khung.mjs`: thêm "Nút Tháo cả con", sửa chữ của "Dòng trạng thái run", rồi chạy `node Docs/ui/khung.mjs`. Đừng sửa tay các bảng trong `Docs/UI.md`.

## Được sửa những file nào

- `Scripts/Core/`: `Run.cs`, `RunSave.cs`, `Bodies.cs`, `Abilities.cs` (chỉ câu mô tả Khế ước máu), `RunEvents.cs` (chỉ khi cần dùng chung đoạn bỏ zombie)
- `Scripts/Game/`: các file `GameController*.cs`
- `Tests/`
- `Docs/GDD.md`, `Docs/ui/khung.mjs`, `AGENTS.md`, và những file mà `khung.mjs` tự ghi ra

Thấy cần sửa file khác, nhất là `Battle.cs`, thì dừng lại và hỏi Phát.

## Không được đụng

- Git: không commit, không tạo nhánh, không sửa `.gitignore`. Antigravity lo phần này.
- `Library/`, `Temp/`, `Logs/`, các file `.csproj`, `.slnx`, `.meta`, và `Resources/ArtLibrary.asset`.
- Hình trong `Art/` và `ArtSource/`.
- Chỉ số của địch, giá cửa hàng, số Thịt mỗi trận, độ bền, và mọi luật khác. Claude sẽ đo lại độ khó sau.
- Không thêm chiêu bấm trong trận, chợ đen, hay luật mất hẳn bộ phận. Những thứ đó không thuộc việc này.
- Không đóng Unity của Phát, không mở thêm Unity trên cùng dự án này, không đụng `tien-trinh.json`.

Code là C# 9. Tên trong code bằng tiếng Anh, chữ hiển thị và chú thích bằng tiếng Việt có dấu, lưu UTF-8 không BOM. `Core` không được dùng `UnityEngine`. Cần số ngẫu nhiên trong `Run` thì chỉ gọi `random.Next()` hoặc `random.Next(max)`.

## Tự kiểm tra

1. Biên dịch thử, cả ba dòng phải báo đạt:

   ```
   powershell -ExecutionPolicy Bypass -File Docs/giao-viec/bien-dich-thu.ps1
   ```

2. Nhờ Phát quay lại Unity, mở Window > General > Test Runner > EditMode, bấm Run All. Trước việc này có 176 bài và đều đạt.
3. Nhờ Phát bấm Play và thử: dòng trên cùng có số máu, thắng một trận có con chết thì màn sau trận nói đúng máu mất vì con nào, bấm "Tháo cả con" thì bộ phận về kho.

Chưa chạy được bước nào thì nói rõ là chưa chạy, đừng ghi là đã đạt.

## Khi xong

Báo cho Phát: đã sửa những file nào, bước kiểm tra nào đã chạy và kết quả ra sao, chỗ nào làm khác với file này và vì sao. Sau đó Claude sẽ đọc lại code, chạy mọi bài kiểm tra và đo lại độ khó, rồi mới tới việc 03.
