# Bố cục giao diện

Đọc file này trước khi thêm hay sửa một màn hình. Luật chơi ở `GDD.md`, mục 7 của nó nói về giao diện.

Bản ngày 30/12/2026, **chờ Phát duyệt**. Làm cho máy tính, màn hình ngang. Phát chưa chốt có làm cho điện thoại hay không.

Mỗi vùng có một trạng thái:

- **Đã có:** số đo lấy từ code trong `Assets/KeKhauXac/Scripts/Game/`.
- **Đang code:** một thread khác đang làm, số đo có thể xê dịch. Khi code vào dự án thì code đúng.
- **Đề xuất:** chưa có trong code. Phát duyệt rồi mới làm.

## Luật chung

- Khung chuẩn 1920x1080. Tọa độ tính từ góc trên bên trái, như các hàm trong `Ui.cs`. Màn hình khác cỡ thì cả khung co giãn theo, phần thừa chỉ có nền.
- Lề 20. Riêng khung cửa hàng và kho có lề 10.
- Mỗi màn hình chỉ có một nút đỏ dẫn đi tiếp. Nút phụ màu xám. Ngoại lệ: các thẻ điểm đến ngang hàng nhau nên đều có nút đỏ, và nút mua Zombie cơ bản cũng đỏ.
- Bầy của bạn luôn ở bên trái, địch luôn ở bên phải, hàng trước của hai bên quay vào giữa. Trận đấu và sau trận dùng cùng vị trí cho 12 ô, bàn khâu xếp giống vậy nhưng thu nhỏ.
- Lá bài nhỏ 200x270, trùm và đệ của trùm 260x330, lá bài lớn 620x530. Chỗ chật thì thu nhỏ cả lá bài (bàn khâu 0,75, cuối run 0,8), không tạo cỡ mới. Có trùm thì cột của nó rộng ra và các con cùng cột nhích theo, xem `GameController.Field.cs`.
- Mô tả đòn của địch hiện khi rê chuột vào lá bài của nó.
- Thứ bấm được thì to lên khi rê chuột (nút 1,05, ô bộ phận 1,07 và nghiêng 2 độ, lá bài 1,04, tờ giấy lớn 1,02), nút nhấn xuống còn 0,95. Chừa ít nhất 8 giữa hai ô để chúng không chạm nhau. Thứ bị khóa thì đứng yên.
- Trong một run, nút Âm thanh và Về menu luôn ở góc trên bên trái.
- Màu lấy từ `Ui.cs`: giấy vàng là của bạn, giấy xám là địch, giấy tím là đột biến, giấy cam là trùm, đỏ là chỉ và máu, cam là cảnh báo.
- **Đề xuất:** chữ cần đọc để ra quyết định không nhỏ hơn 16. Hiện mô tả trên địch, ô combo, ô khả năng, món bán và lá bài lớn đang là 14, và có chỗ tự co xuống 9 tới 12. Trên màn hình 1366x768, chữ 14 chỉ còn khoảng 10 điểm ảnh.
- **Đề xuất:** chữ dài quá thì rút câu, không thu nhỏ chữ dưới 14.

## Đi từ màn này sang màn kia

```mermaid
flowchart TD
  Menu[Menu chính] -->|Sổ khâu xác| So[Sổ khâu xác]
  So --> Menu
  Menu -->|Run mới| Bai[Bãi xác: chọn cơ thể]
  Menu -->|Chơi tiếp| Do[Bước đang dở của run]
  Bai --> Duong[Chọn đường]
  Duong -->|Trận thường, trận khó| Ban[Bàn khâu]
  Duong -->|Trận sự kiện| Su[Sự kiện]
  Su --> Ban
  Ban -->|Vào trận| Tran[Trận đấu]
  Tran --> Sau[Sau trận]
  Sau -->|Xem lại| Tran
  Sau -->|Thắng| Nhat[Nhặt bộ phận]
  Nhat -->|Sau trận 2, 4, 6, 8, 10| Kha[Chọn khả năng]
  Nhat -->|Các trận khác| Ke[Trận kế]
  Kha --> Ke
  Ke -->|Trận thường| Duong
  Ke -->|Trùm| Ban
  Sau -->|Thua trùm| Ban
  Sau -->|Thua trận thường| Thua[Không được nhặt]
  Thua -->|Tới lượt chọn khả năng| Kha
  Thua -->|Chưa tới lượt| Ke
  Sau -->|Hạ Nhà khoa học lần đầu| Het[Hết run]
  Sau -->|Hạ Nhà khoa học từ run sau| Ban
  Sau -->|Thắng trận cuối| Ket[Chọn kết thúc]
  Sau -->|Thua 3 trận, hoặc thua trận cuối| Het
  Ket --> Het
  Het -->|Run mới| Bai
  Het -->|Về menu| Menu
```

Mọi màn trong run đều có nút Về menu. Bấm nó thì run được lưu, menu hiện nút Chơi tiếp.

## Menu chính

![Menu chính](ui/menu.svg)

<!-- khung:menu -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Tên game | 140, 130 | 900 x 110 |  | Đã có | Cỡ 96, canh trái |
| Hàng chỉ đỏ | 144, 250 | 640 x 12 |  | Đã có |  |
| Câu dẫn | 140, 274 | 900 x 40 |  | Đã có | Cỡ 24 |
| Nút Chơi tiếp | 140, 380 | 420 x 76 |  | Đang code | Chỉ hiện khi có run dở. Không có thì Run mới là nút đỏ |
| Nút Run mới, Sổ, Thoát | 140, 472 | 420 x 76 | 3 ô, bước dọc 92 | Đã có | Sau này có Cài đặt thì chèn trên Thoát |
| Cơ thể của bạn | 1080, 110 | 700 x 840 |  | Đã có |  |
| Đầu của bạn | 1345, 196 | 170 x 180 |  | Đã có | Luôn có, không phải mảnh ẩn |
| Thân của bạn | 1315, 390 | 230 x 270 |  | Đã có | Như trên |
| Trái tim | 1355, 530 | 150 x 100 |  | Đã có |  |
| Hai tay | 1120, 410 | 180 x 200 | 2 ô, bước ngang 440 | Đã có |  |
| Hai chân | 1270, 680 | 150 x 220 | 2 ô, bước ngang 170 | Đã có | Mảnh chưa tìm là miếng giấy tối có dấu hỏi. Bấm vào thì mở sổ |
| Dòng thống kê | 140, 1000 | 1200 x 34 |  | Đã có |  |
<!-- /khung -->

## Sổ khâu xác

![Sổ khâu xác](ui/so.svg)

Một số bộ phận có sẵn từ đầu, số còn lại mở bằng ADN ở nút dưới đáy khung chi tiết và có từ run sau. Món chưa mở vẫn cho xem tác dụng, để người chơi biết mình mua gì.

<!-- khung:so -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Nút Về menu | 20, 20 | 200 x 56 |  | Đã có |  |
| Tiêu đề | 0, 16 | 1920 x 64 |  | Đã có |  |
| Thẻ trang | 20, 110 | 270 x 72 | 7 ô, bước dọc 84 | Đã có | Mỗi thẻ kèm số đã mở trên tổng |
| Trang giấy | 310, 110 | 1050 x 900 |  | Đã có |  |
| Lưới món | 315, 118 | 198 x 190 | 20 ô, bước ngang 208.5, dọc 205 | Đã có | Bộ phận chưa mở vẫn hiện tên, mảnh ẩn thì ghi chưa tìm thấy |
| Số ADN | 1380, 14 | 520 x 40 |  | Đã có |  |
| Cách kiếm ADN | 1380, 56 | 520 x 30 |  | Đã có |  |
| Khung chi tiết | 1380, 110 | 520 x 900 |  | Đã có |  |
| Nút Mở khóa | 1465, 922 | 350 x 64 |  | Đã có | Chỉ hiện với bộ phận chưa mở. Thiếu ADN thì thay bằng dòng còn thiếu bao nhiêu |
<!-- /khung -->

## Bãi xác

![Bãi xác](ui/bai-xac.svg)

Đang có run dở thì có thêm một dòng nhắc rằng run mới sẽ xóa run đó. Khi game có cấp khó, chỗ chọn cấp nằm giữa thẻ cơ thể và hai danh sách, y 586 tới 636.

<!-- khung:bai-xac -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Nút Về menu | 20, 20 | 200 x 56 |  | Đã có |  |
| Tiêu đề | 0, 50 | 1920 x 100 |  | Đã có |  |
| Câu dẫn | 0, 155 | 1920 x 40 |  | Đã có |  |
| Thẻ cơ thể | 410, 240 | 520 x 330 | 2 ô, bước ngang 580 | Đã có | Canh giữa. Bấm là vào run |
| Danh sách phần cơ thể | 260, 650 | 680 x 300 |  | Đã có | Chuyển vào sổ khi sổ có trang cơ thể khởi đầu |
| Danh sách cơ thể khởi đầu | 980, 650 | 680 x 300 |  | Đã có | Như trên |
| Dòng thống kê | 0, 1000 | 1920 x 34 |  | Đã có |  |
<!-- /khung -->

## Chọn đường

![Chọn đường](ui/chon-duong.svg)

<!-- khung:chon-duong -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Nút Âm thanh, Về menu | 20, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tiêu đề | 460, 20 | 1000 x 60 |  | Đã có |  |
| Dòng bầy và số trận thua | 0, 84 | 1920 x 34 |  | Đã có |  |
| Thẻ điểm đến | 80, 140 | 560 x 690 | 3 ô, bước ngang 600 | Đã có | Thường 2 thẻ, có Dò đường thì 3. Canh giữa |
| Ô địch trong thẻ | 95, 264 | 260 x 108 | 6 ô, bước ngang 270, dọc 118 | Đã có | Hàng trước bên trái, hàng sau bên phải |
| Bộ phận có thể rơi | 100, 630 | 520 x 100 |  | Đã có |  |
| Nút Tới đây | 230, 746 | 260 x 64 |  | Đã có |  |
| Trùm chặng này | 0, 860 | 1920 x 118 |  | Đã có |  |
<!-- /khung -->

## Trận sự kiện

![Trận sự kiện](ui/su-kien.svg)

Màn này đã có trong code, dựng tạm theo khung dưới đây. Bố cục vẫn là đề xuất, Phát chưa duyệt. Chọn xong thì các lựa chọn được thay bằng nút Vào bàn khâu (1200, 370, cỡ 320 x 76), kết quả hiện trong khung lời kể. Trận sự kiện hiện ở Chọn đường như một điểm đến, nên lúc tới đây người chơi đã thấy đội hình địch. Chọn xong thì vào bàn khâu.

<!-- khung:su-kien -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Tiêu đề | 460, 20 | 1000 x 60 |  | Đề xuất |  |
| Nút Âm thanh, Về menu | 20, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Hình và lời kể | 160, 130 | 760 x 560 |  | Đề xuất |  |
| Lựa chọn | 960, 130 | 800 x 172 | 3 ô, bước dọc 194 | Đề xuất | 2 hoặc 3 lựa chọn. Ghi rõ cái giá trước khi bấm |
| Nhãn dải bầy | 0, 736 | 1920 x 30 |  | Đề xuất |  |
| Dải bầy | 324, 770 | 200 x 270 | 6 ô, bước ngang 212 | Đề xuất | Lựa chọn cần hy sinh thì bấm một con ở đây |
<!-- /khung -->

## Bàn khâu

![Bàn khâu](ui/ban-khau.svg)

Kho, cửa hàng, bầy và địch nằm chung một màn hình, theo GDD. Đây là màn chật nhất: thêm gì vào thì phải bớt chỗ khác. Hình vẽ lúc mọi ô đều hiện, còn thường thì nhiều ô ẩn đi.

<!-- khung:ban-khau -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Tên màn hình | 20, 2 | 150 x 44 |  | Đã có | Cỡ 32, đậm |
| Nút Âm thanh, Về menu | 176, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tên trận địch | 1470, 2 | 440 x 44 |  | Đã có | Trùm và trận khó màu cam |
| Bầy, hàng sau | 76, 76 | 150 x 203 | 3 ô, bước dọc 209 | Đã có |  |
| Bầy, hàng trước | 235, 76 | 150 x 203 | 3 ô, bước dọc 209 | Đã có |  |
| Địch, hàng trước | 1535, 76 | 150 x 203 | 3 ô, bước dọc 209 | Đã có | Trùm và đệ to hơn, 260x330 trong trận, cột tự rộng ra |
| Địch, hàng sau | 1694, 76 | 150 x 203 | 3 ô, bước dọc 209 | Đã có |  |
| Dòng trạng thái run | 460, 2 | 1000 x 44 |  | Đã có |  |
| Dòng gợi ý trận | 460, 46 | 1000 x 26 |  | Đã có | Rê chuột hoặc bấm vào một địch thì hiện mô tả của nó |
| Ô khả năng | 460, 76 | 180 x 100 | 5 ô, bước dọc 108 | Đã có | Tối đa 5 vì mỗi run có 5 lần chọn. Tiến hóa thì đổi tên tại chỗ |
| Lá bài lớn | 650, 76 | 620 x 530 |  | Đã có |  |
| Não | 662, 122 | 130 x 90 |  | Đã có |  |
| Đầu | 845, 122 | 230 x 90 |  | Đã có | Có gen Hai đầu thì chia thành hai ô 148x90 ở x 808 và 964 |
| Não thứ hai | 1128, 122 | 130 x 90 |  | Đang code | Chỉ hiện khi có gen Hai não. Số đo suy ra từ ô Não bên trái |
| Tay thứ hai | 664, 240 | 172 x 116 |  | Đã có | Chỉ hiện khi có gen Đa chi. Không có thì vẽ cánh tay còn lại của ô Tay |
| Thân | 890, 242 | 140 x 112 |  | Đã có | Gen Hai thân: hai ô 108x112 cạnh nhau ở x 850 và 962. Chỉ đỏ đứt nét nối các phần vào Thân |
| Tay | 1084, 240 | 172 x 116 |  | Đã có |  |
| Gen | 666, 410 | 160 x 64 | 2 ô, bước ngang 428 | Đã có |  |
| Chân | 845, 384 | 230 x 90 |  | Đã có |  |
| Máu và câu mô tả | 660, 484 | 600 x 114 |  | Đã có |  |
| Ô combo | 1280, 76 | 180 x 136 | 3 ô, bước dọc 144 | Đã có | 3 combo gần đủ nhất của con đang chọn, đủ bộ thì sáng lên |
| Nút Lách đi | 460, 628 | 340 x 64 |  | Đã có | Chỉ hiện khi có Chân phải |
| Nút Vào trận | 820, 628 | 280 x 64 |  | Đã có |  |
| Nút Nhịp đập | 1120, 628 | 340 x 64 |  | Đã có | Chỉ hiện khi có Trái tim |
| Dòng nhắc | 460, 694 | 1000 x 26 |  | Đã có |  |
| Khung cửa hàng | 10, 736 | 1900 x 120 |  | Đã có |  |
| Thịt | 24, 744 | 166 x 104 |  | Đề xuất | Số to ngay cạnh hàng bán, thay cho chữ Cửa hàng |
| Món bán | 200, 744 | 210 x 104 | 5 ô, bước ngang 218 | Đã có |  |
| Nút Zombie cơ bản | 1310, 744 | 186 x 104 |  | Đã có |  |
| Nút Đổi hàng | 1506, 744 | 186 x 104 |  | Đã có |  |
| Ô Bán lại | 1702, 744 | 186 x 104 |  | Đã có |  |
| Khung kho | 10, 864 | 1900 x 212 |  | Đã có |  |
| Ô kho | 20, 872 | 163 x 94 | 22 ô, bước ngang 171, dọc 102 | Đã có | Quá 22 loại thì thu nhỏ còn 16 cột, ô rộng 110 |
<!-- /khung -->

## Trận đấu

![Trận đấu](ui/tran-dau.svg)

GDD ghi rằng trong trận, chạm vào lá bài nhỏ thì mở đầy đủ. Game chưa làm được việc đó, và một phần tư màn hình phía dưới đang trống, nên khung soi lá bài đặt ở đó.

Ví dụ: Y tá bom không ném bom khi mồi chết. Bấm vào nó, khung soi cho thấy Đầu y tá đã hỏng vì Kẻ nhai sọ.

<!-- khung:tran-dau -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Tên màn hình | 20, 2 | 150 x 44 |  | Đã có | Cỡ 32, đậm |
| Nút Âm thanh, Về menu | 176, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tên trận địch | 1470, 2 | 440 x 44 |  | Đã có | Trùm và trận khó màu cam |
| Bầy, hàng sau | 20, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có |  |
| Bầy, hàng trước | 232, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có |  |
| Địch, hàng trước | 1488, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có | Trùm và đệ to hơn, 260x330 trong trận, cột tự rộng ra |
| Địch, hàng sau | 1700, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có |  |
| Số vòng | 460, 76 | 1000 x 44 |  | Đã có |  |
| Nhật ký | 500, 136 | 920 x 440 |  | Đã có | Cỡ 20, dòng mới ở dưới |
| Tạm dừng, Tốc độ, Bỏ qua | 630, 616 | 200 x 56 | 3 ô, bước ngang 230 | Đã có |  |
| Ô khả năng | 494, 716 | 180 x 100 | 5 ô, bước ngang 188 | Đã có | Canh giữa. Kích hoạt thì lóe sáng |
| Khung soi lá bài | 20, 910 | 1880 x 150 |  | Đề xuất | Bấm lá bài thì tự tạm dừng |
<!-- /khung -->

## Sau trận

![Sau trận](ui/sau-tran.svg)

Cùng màn với trận đấu, chỉ đổi khoảng giữa.

<!-- khung:sau-tran -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Tên màn hình | 20, 2 | 150 x 44 |  | Đã có | Cỡ 32, đậm |
| Nút Âm thanh, Về menu | 176, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tên trận địch | 1470, 2 | 440 x 44 |  | Đã có | Trùm và trận khó màu cam |
| Bầy, hàng sau | 20, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có |  |
| Bầy, hàng trước | 232, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có |  |
| Địch, hàng trước | 1488, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có | Trùm và đệ to hơn, 260x330 trong trận, cột tự rộng ra |
| Địch, hàng sau | 1700, 76 | 200 x 270 | 3 ô, bước dọc 278 | Đã có |  |
| Thắng hoặc thua | 460, 76 | 1000 x 100 |  | Đã có | Kèm số vòng ở dưới |
| Bảng số liệu | 520, 188 | 900 x 424 |  | Đã có | Hàng cao tối đa 32, nhiều con thì thu lại |
| Nút Xem lại | 680, 626 | 260 x 64 |  | Đã có |  |
| Nút đi tiếp | 980, 626 | 260 x 64 |  | Đã có | Chữ đổi theo bước kế tiếp |
| Tin sau trận | 460, 702 | 1000 x 150 |  | Đã có |  |
| Khung soi lá bài | 20, 910 | 1880 x 150 |  | Đề xuất | Bấm lá bài thì tự tạm dừng |
<!-- /khung -->

## Nhặt bộ phận

![Nhặt bộ phận](ui/nhat-do.svg)

Đề xuất dồn hai hàng lên trên để có chỗ cho dải bầy. Hiện người chơi phải nhớ bầy mình đang thiếu gì khi chọn.

<!-- khung:nhat-do -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Nút Âm thanh, Về menu | 20, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tiêu đề | 460, 20 | 1000 x 60 |  | Đề xuất | Đang ở y 70 |
| Nhãn hàng bộ phận | 0, 104 | 1920 x 40 |  | Đề xuất | Đang ở y 190 |
| Hàng bộ phận | 50, 156 | 340 x 190 | 5 ô, bước ngang 370 | Đề xuất | 3 tới 5 món, canh giữa. Đang ở y 250 |
| Nhãn hàng gen | 0, 372 | 1920 x 40 |  | Đề xuất | Đang ở y 520 |
| Hàng gen | 605, 424 | 340 x 190 | 2 ô, bước ngang 370 | Đề xuất | Chỉ sau trận khó và trùm. Đang ở y 580 |
| Nút Bỏ qua | 830, 650 | 260 x 60 |  | Đề xuất | Đang ở y 880 |
| Nhãn dải bầy | 0, 736 | 1920 x 30 |  | Đề xuất |  |
| Dải bầy | 324, 770 | 200 x 270 | 6 ô, bước ngang 212 | Đề xuất | Lá bài nhỏ, canh giữa theo số con |
<!-- /khung -->

## Chọn khả năng

![Chọn khả năng](ui/kha-nang.svg)

Dải bầy đặt cùng chỗ với màn nhặt bộ phận.

<!-- khung:kha-nang -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Nút Âm thanh, Về menu | 20, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tiêu đề | 460, 20 | 1000 x 60 |  | Đề xuất | Đang ở y 90 |
| Câu phụ | 0, 84 | 1920 x 36 |  | Đề xuất | Đang ở y 165 |
| Thẻ khả năng | 290, 134 | 420 x 440 | 3 ô, bước ngang 460 | Đề xuất | Màu theo bậc. Đang ở y 250 |
| Nút Đổi thẻ | 600, 610 | 340 x 70 |  | Đề xuất | Đang ở y 760 |
| Nút Bỏ qua | 980, 610 | 340 x 70 |  | Đề xuất | Đang ở y 760 |
| Nhãn dải bầy | 0, 736 | 1920 x 30 |  | Đề xuất |  |
| Dải bầy | 324, 770 | 200 x 270 | 6 ô, bước ngang 212 | Đề xuất | Lá bài nhỏ, canh giữa theo số con |
<!-- /khung -->

## Chọn kết thúc

![Chọn kết thúc](ui/ket-thuc.svg)

<!-- khung:ket-thuc -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Nút Âm thanh, Về menu | 20, 6 | 128 x 36 | 2 ô, bước ngang 136 | Đang code |  |
| Tiêu đề | 0, 60 | 1920 x 70 |  | Đã có |  |
| Câu dẫn | 0, 135 | 1920 x 40 |  | Đã có |  |
| Nút Khâu tiếp | 640, 210 | 640 x 80 |  | Đã có | Vào kết thúc Bá chủ. Ẩn đi khi đã tháo con đầu tiên |
| Câu nhắc tháo chỉ | 0, 330 | 1920 x 40 |  | Đã có |  |
| Bầy để tháo | 324, 400 | 200 x 270 | 6 ô, bước ngang 212 | Đã có | Tháo hết thì vào kết thúc Hi sinh |
<!-- /khung -->

## Hết run

![Hết run](ui/het-run.svg)

<!-- khung:het-run -->
| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |
|---|---|---|---|---|---|
| Tiêu đề | 0, 80 | 1920 x 100 |  | Đã có | Hoặc Hết run, Bá chủ, Hi sinh |
| Lời kể | 0, 190 | 1920 x 130 |  | Đã có |  |
| Nhãn bầy | 0, 340 | 1920 x 30 |  | Đã có |  |
| Bầy cuối cùng | 324, 380 | 160 x 216 | 6 ô, bước ngang 212 | Đã có |  |
| ADN của run | 0, 612 | 1920 x 40 |  | Đã có |  |
| Nút Đánh lại trận cuối | 580, 680 | 360 x 76 |  | Đã có | Chỉ sau khi xem kết thúc. Không có nó thì Run mới nằm giữa, x 780 |
| Nút Run mới | 980, 680 | 360 x 76 |  | Đã có |  |
| Nút Về menu | 780, 776 | 360 x 60 |  | Đã có |  |
| Nút Mở khóa bộ phận | 780, 852 | 360 x 60 |  | Đã có | Mở sổ khâu xác. Ẩn khi đã mở hết |
<!-- /khung -->

## Sửa bản này

Số đo nằm trong `ui/khung.mjs`. Sửa ở đó rồi chạy lệnh dưới đây ở gốc dự án. Nó vẽ lại các hình, ghi lại các bảng và báo nếu có vùng đè nhau.

```
node Docs/ui/khung.mjs
```

Code xong một vùng Đề xuất hoặc Đang code thì bỏ `st` của vùng đó trong `khung.mjs` để nó thành Đã có, và sửa số đo cho khớp code.
