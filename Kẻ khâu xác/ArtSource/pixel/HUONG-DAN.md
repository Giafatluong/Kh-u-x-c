# Bộ hình pixel: cách đưa vào game

Cần `ArtImporter.cs` giữ màu và không cắt vuông ảnh. Sửa phần nhập ảnh trước, rồi chép các thư mục con ở đây vào `Art`.

## Nhập ảnh
- Giữ nguyên màu và alpha của PNG, không cắt viền, không đổi kích thước (tọa độ điểm nối tính trên đúng kích thước này).
- Point filter, không nén, không mipmap, Full Rect.
- Một điểm ảnh của hình = 2 điểm trên giao diện 1920x1080. Chó gặm và Xe bọc thép phóng 3 lần.

## Ghép một cơ thể
`bo-phan.json` có `images.<tên>.joints`. Gốc tọa độ ở góc trên bên trái, x sang phải, y xuống dưới.
- Ghép bằng cách đặt điểm nối của mảnh trùng điểm nối trên Thân: `neck` với `neck`, `shoulder` với `shoulder_left` hoặc `shoulder_right`, `waist` với `waist`.
- Tay phải là ảnh lật ngang của tay trái: x mới = rộng - 1 - x.
- Thứ tự vẽ từ sau ra trước: Chân, cặp tay thêm (Đa chi), cặp tay chính, Thân, Đầu, chỉ đỏ.
- Mỗi bộ phận Tay vẽ thành một cặp hai bên. Luật và sát thương không đổi.
- Gen Đa chi: cặp tay thêm xoay quanh điểm (giữa ảnh, y=5), giơ lên 130 độ, đặt vào điểm vai của Thân cộng y 7. Không làm mịn khi xoay.
- Gen Hai đầu: mỗi đầu lệch 12 điểm sang hai bên cổ, nghiêng ra ngoài 10 độ, thấp hơn 4 điểm. Đầu thứ nhất vẽ sau cùng.
- Chỉ đỏ chỉ có trên zombie của người chơi: vạch dọc 3 điểm, cách nhau 2 điểm, ở cổ, eo và hai vai. Màu #D6241E, chân vạch #6E0E0E. Hàm `body` và `stitch` trong `lib.py` là bản mẫu chạy được.
- Chưa gắn Chân: vẽ `leg_normal`, không có hiệu ứng. Bị phá Chân trong trận: có sẵn `leg_broken` (chân cụt quấn băng). Phát chưa chốt hai ý này.
- Không có hình cho gen Bốn chân. Phát đã bỏ gen này ("k hợp lí lắm, k cần làm"), cần gỡ khỏi game.

## Địch
- Cách nhanh: `Enemies/<tên>.png` là hình ghép sẵn, trùng tên file mà `Art.cs` đang tìm.
- Địch thường (chưa đột biến) luôn là người sống: mặt và da người bình thường. Các mảnh tên `enemy_*` là bản người sống, chỉ dùng cho địch. Bản xác trong `Parts/` dùng khi người chơi nhặt được, không dùng cho địch thường.
- Dân thường và Y tá có thêm ba khuôn mặt: `enemy_civilian_2` đến `_4`, `enemy_nurse_2` đến `_4`. Chọn ngẫu nhiên khi sinh địch, luật không đổi. Không bắt buộc.
- Mười hai địch mới (Lính khiên, Đồ tể, Lính bắn tỉa, Nhân viên khử trùng, Sĩ quan, Xác phình, Kẻ phun axit, Song sinh, Kẻ mọc lại, Mẹ ấu trùng, Ấu trùng, Kẻ trườn): mỗi con có mảnh riêng, trừ `mutant_larva` và `mutant_crawler` là hình liền một khối như Chó gặm, phóng 3 lần. Song sinh có hai đầu trong cùng một mảnh Đầu.
- Muốn từng mảnh rời ra khi chết thì ghép từ mảnh theo mục `enemies` trong `bo-phan.json`.
- Trùm hình người được vẽ liền cả người rồi mới cắt thành mảnh, nên ghép theo điểm nối là ra đúng hình gốc từng điểm ảnh. Tay trái và tay phải là hai file riêng; file tay phải đã lật sẵn, ghép vẫn lật như các địch khác.
- Bốn bản Nhà khoa học (`boss_scientist`, `_vaccine`, `_gas`, `_final`) mỗi bản có đủ mảnh riêng.

## Lá bài
- `card_paper_zombie`, `card_paper_enemy`, `card_paper_mutant` (mới): 100x135, hiện 200x270. `card_paper_boss` (mới): 130x165, hiện 260x330.
- Lá bài hiện nay là 200x206, nên cần cao thêm. Tên ở dải trên (y 0 đến 34), thanh máu cách đáy 12, chân nhân vật cách đáy 32.
- Vẽ giấy với màu trắng, bỏ phần pha màu giấy trong `Art.Paint`, vì giấy đã có màu riêng.
- `morgue_table_bg`: 960x540, phóng 2 lần. `part_scrap_paper`: 64x40, có thể kéo 9 phần.
- Dòng mô tả đòn của địch: đề xuất hiện khi rê chuột, Phát chưa chốt.

## Ở bàn khâu
Cùng những ảnh này nhưng tách ra, nối bằng đường chỉ đỏ đứt nét. 
