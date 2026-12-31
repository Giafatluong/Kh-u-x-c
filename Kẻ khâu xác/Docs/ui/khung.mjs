// Nguồn số đo của mọi khung giao diện. Sửa số ở đây rồi chạy:  node Docs/ui/khung.mjs
// Nó ghi lại các file SVG trong Docs/ui/ và các bảng số đo trong Docs/UI.md. Đừng sửa tay hai thứ đó.
// Tọa độ tính từ góc trên bên trái, khung 1920x1080, giống Ui.cs.
import { readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));

export const STATUS = {
  co: ['Đã có', '#eee4cf'],
  lam: ['Đang code', '#7fb4dc'],
  dx: ['Đề xuất', '#e09a3e'],
};

// e(tên, x, y, rộng, cao, loại, thêm). Loại quyết định màu nền trong hình.
// thêm: st = trạng thái, n/m = số cột/số hàng, dx/dy = bước lặp, note = ghi chú trong bảng, t = chữ trong hình
const e = (name, x, y, w, h, kind = 'panel', o = {}) => ({ name, x, y, w, h, kind, st: 'co', n: 1, m: 1, dx: 0, dy: 0, ...o });

const runButtons = x => e('Nút Âm thanh, Về menu', x, 6, 128, 36, 'grey', { st: 'lam', n: 2, dx: 136, t: ['Âm thanh', 'Về menu'] });
const squadStrip = [
  e('Nhãn dải bầy', 0, 736, 1920, 30, 'text', { st: 'dx', t: 'Bầy của bạn' }),
  e('Dải bầy', 324, 770, 200, 270, 'paper', { st: 'dx', n: 6, dx: 212, t: 'Zombie', note: 'Lá bài nhỏ, canh giữa theo số con' }),
];
const sides = (scale, back, front, enemyFront, enemyBack) => [
  e('Tên màn hình', 20, 2, 150, 44, 'text', { note: 'Cỡ 32, đậm' }),
  runButtons(176),
  e('Tên trận địch', 1470, 2, 440, 44, 'text', { t: 'Địch: Đám dân thường', note: 'Trùm và trận khó màu cam' }),
  e('Bầy, hàng sau', back, 76, 200 * scale, Math.round(270 * scale), 'paper', { m: 3, dy: Math.round(278 * scale), t: 'Hàng sau' }),
  e('Bầy, hàng trước', front, 76, 200 * scale, Math.round(270 * scale), 'paper', { m: 3, dy: Math.round(278 * scale), t: 'Hàng trước' }),
  e('Địch, hàng trước', enemyFront, 76, 200 * scale, Math.round(270 * scale), 'enemy', { m: 3, dy: Math.round(278 * scale), t: 'Địch trước', note: 'Trùm và đệ to hơn, 260x330 trong trận, cột tự rộng ra' }),
  e('Địch, hàng sau', enemyBack, 76, 200 * scale, Math.round(270 * scale), 'enemy', { m: 3, dy: Math.round(278 * scale), t: 'Địch sau' }),
];
const battleSides = sides(1, 20, 232, 1488, 1700);
const sewingSides = sides(0.75, 76, 235, 1535, 1694);
const inspect = e('Khung soi lá bài', 20, 910, 1880, 150, 'panel', { st: 'dx', t: 'Soi lá bài: bấm một con để xem đủ bộ phận, độ bền và câu mô tả', note: 'Bấm lá bài thì tự tạm dừng' });

export const SCREENS = [
  {
    id: 'menu', title: 'Menu chính', els: [
      e('Tên game', 140, 130, 900, 110, 'text', { t: 'KẺ KHÂU XÁC', size: 96, left: 1, note: 'Cỡ 96, canh trái' }),
      e('Hàng chỉ đỏ', 144, 250, 640, 12, 'text', { t: '' }),
      e('Câu dẫn', 140, 274, 900, 40, 'text', { left: 1, t: 'Họ ghi hai chữ “thất bại”. Bạn tự khâu mình lại.', note: 'Cỡ 24' }),
      e('Nút Chơi tiếp', 140, 380, 420, 76, 'red', { st: 'lam', t: 'Chơi tiếp', note: 'Chỉ hiện khi có run dở. Không có thì Run mới là nút đỏ' }),
      e('Nút Run mới, Sổ, Thoát', 140, 472, 420, 76, 'grey', { m: 3, dy: 92, t: ['Run mới', 'Sổ khâu xác', 'Thoát'], note: 'Sau này có Cài đặt thì chèn trên Thoát' }),
      e('Cơ thể của bạn', 1080, 110, 700, 840, 'paper', { t: '' }),
      e('Đầu của bạn', 1345, 196, 170, 180, 'enemy', { t: 'Đầu', note: 'Luôn có, không phải mảnh ẩn' }),
      e('Thân của bạn', 1315, 390, 230, 270, 'enemy', { t: '', note: 'Như trên' }),
      e('Trái tim', 1355, 530, 150, 100, 'part'),
      e('Hai tay', 1120, 410, 180, 200, 'part', { n: 2, dx: 440, t: ['Tay phải', 'Tay trái'] }),
      e('Hai chân', 1270, 680, 150, 220, 'part', { n: 2, dx: 170, t: ['Chân phải', 'Chân trái'], note: 'Mảnh chưa tìm là miếng giấy tối có dấu hỏi. Bấm vào thì mở sổ' }),
      e('Dòng thống kê', 140, 1000, 1200, 34, 'text', { left: 1, t: 'Đã đi 12 run, thắng 3' }),
    ],
  },
  {
    id: 'so', title: 'Sổ khâu xác', els: [
      e('Nút Về menu', 20, 20, 200, 56, 'grey', { t: 'Về menu' }),
      e('Tiêu đề', 0, 16, 1920, 64, 'text', { t: 'Sổ khâu xác', size: 44, over: 1 }),
      e('Thẻ trang', 20, 110, 270, 72, 'grey', { m: 7, dy: 84, t: ['Mảnh ẩn 2/5', 'Đầu 4/5', 'Thân', 'Tay', 'Chân', 'Não', 'Gen'], note: 'Mỗi thẻ kèm số đã mở trên tổng' }),
      e('Trang giấy', 310, 110, 1050, 900, 'panel', { t: '' }),
      e('Lưới món', 315, 118, 198, 190, 'paper', { n: 5, m: 4, dx: 208.5, dy: 205, t: 'Món', note: 'Bộ phận chưa mở vẫn hiện tên, mảnh ẩn thì ghi chưa tìm thấy' }),
      e('Số ADN', 1380, 14, 520, 40, 'text', { t: 'Bạn có 12 ADN', size: 30, over: 1 }),
      e('Cách kiếm ADN', 1380, 56, 520, 30, 'text', { t: 'Thắng 1 trận được 1 ADN, hạ trùm được 3', over: 1 }),
      e('Khung chi tiết', 1380, 110, 520, 900, 'paper', { t: 'Hình lớn, tên, tác dụng, chỗ kiếm' }),
      e('Nút Mở khóa', 1465, 922, 350, 64, 'red', { t: 'Mở khóa: 4 ADN', over: 1, note: 'Chỉ hiện với bộ phận chưa mở. Thiếu ADN thì thay bằng dòng còn thiếu bao nhiêu' }),
    ],
  },
  {
    id: 'bai-xac', title: 'Bãi xác: chọn cơ thể', els: [
      e('Nút Về menu', 20, 20, 200, 56, 'grey', { t: 'Về menu' }),
      e('Tiêu đề', 0, 50, 1920, 100, 'text', { t: 'KẺ KHÂU XÁC', size: 72, over: 1 }),
      e('Câu dẫn', 0, 155, 1920, 40, 'text', { t: 'Bạn tỉnh dậy. Chọn một cơ thể để khâu mình vào.' }),
      e('Thẻ cơ thể', 410, 240, 520, 330, 'paper', { n: 2, dx: 580, t: 'Tên, đồ mang sẵn, luật riêng', note: 'Canh giữa. Bấm là vào run' }),
      e('Danh sách phần cơ thể', 260, 650, 680, 300, 'text', { t: 'Phần cơ thể của bạn', note: 'Chuyển vào sổ khi sổ có trang cơ thể khởi đầu' }),
      e('Danh sách cơ thể khởi đầu', 980, 650, 680, 300, 'text', { t: 'Cơ thể khởi đầu', note: 'Như trên' }),
      e('Dòng thống kê', 0, 1000, 1920, 34, 'text', { t: 'Đã đi 12 run, thắng 3' }),
    ],
  },
  {
    id: 'chon-duong', title: 'Chọn đường', els: [
      runButtons(20),
      e('Tiêu đề', 460, 20, 1000, 60, 'text', { t: 'Trận 5/12: chọn điểm đến', size: 40 }),
      e('Dòng bầy và số trận thua', 0, 84, 1920, 34, 'text', { t: 'Bầy của bạn: Zombie cào, Y tá bom     Thua 1/3' }),
      e('Thẻ điểm đến', 80, 140, 560, 690, 'panel', { n: 3, dx: 600, t: '', note: 'Thường 2 thẻ, có Dò đường thì 3. Canh giữa' }),
      e('Ô địch trong thẻ', 95, 264, 260, 108, 'enemy', { n: 2, m: 3, dx: 270, dy: 118, t: ['Trước', 'Sau'], byCol: 1, copies: [600, 1200], note: 'Hàng trước bên trái, hàng sau bên phải' }),
      e('Bộ phận có thể rơi', 100, 630, 520, 100, 'text', { t: 'Có thể rơi: Tay bom, Đầu chó', copies: [600, 1200] }),
      e('Nút Tới đây', 230, 746, 260, 64, 'red', { t: 'Tới đây', copies: [600, 1200] }),
      e('Trùm chặng này', 0, 860, 1920, 118, 'text', { t: 'Trùm cuối chặng này: tên, máu, đòn, cơ chế' }),
    ],
  },
  {
    id: 'su-kien', title: 'Trận sự kiện', els: [
      e('Tiêu đề', 460, 20, 1000, 60, 'text', { st: 'dx', t: 'Tên sự kiện', size: 40 }),
      runButtons(20),
      e('Hình và lời kể', 160, 130, 760, 560, 'panel', { st: 'dx', t: 'Hình và 2 tới 3 câu kể' }),
      e('Lựa chọn', 960, 130, 800, 172, 'paper', { st: 'dx', m: 3, dy: 194, t: 'Được gì, mất gì', note: '2 hoặc 3 lựa chọn. Ghi rõ cái giá trước khi bấm' }),
      ...squadStrip.map(s => s.name === 'Dải bầy' ? { ...s, note: 'Lựa chọn cần hy sinh thì bấm một con ở đây' } : s),
    ],
  },
  {
    id: 'ban-khau', title: 'Bàn khâu', els: [
      ...sewingSides,
      e('Dòng trạng thái run', 460, 2, 1000, 44, 'text', { t: 'Trận 5/12     Trùm: Xe bọc thép     Thua 1/3' }),
      e('Dòng gợi ý trận', 460, 46, 1000, 26, 'text', { t: 'Có thể rơi: ...', size: 18, note: 'Rê chuột hoặc bấm vào một địch thì hiện mô tả của nó' }),
      e('Ô khả năng', 460, 76, 180, 100, 'ability', { m: 5, dy: 108, t: 'Khả năng', note: 'Tối đa 5 vì mỗi run có 5 lần chọn. Tiến hóa thì đổi tên tại chỗ' }),
      e('Lá bài lớn', 650, 76, 620, 530, 'paper', { t: '' }),
      e('Não', 662, 122, 130, 90, 'part'),
      e('Đầu', 845, 122, 230, 90, 'part', { note: 'Có gen Hai đầu thì chia thành hai ô 148x90 ở x 808 và 964' }),
      e('Não thứ hai', 1128, 122, 130, 90, 'part', { st: 'lam', t: 'Não 2', note: 'Chỉ hiện khi có gen Hai não. Số đo suy ra từ ô Não bên trái' }),
      e('Tay thứ hai', 664, 240, 172, 116, 'part', { t: 'Tay 2', note: 'Chỉ hiện khi có gen Đa chi. Không có thì vẽ cánh tay còn lại của ô Tay' }),
      e('Thân', 890, 242, 140, 112, 'part', { note: 'Gen Hai thân: hai ô 108x112 cạnh nhau ở x 850 và 962. Chỉ đỏ đứt nét nối các phần vào Thân' }),
      e('Tay', 1084, 240, 172, 116, 'part'),
      e('Gen', 666, 410, 160, 64, 'part', { n: 2, dx: 428 }),
      e('Chân', 845, 384, 230, 90, 'part'),
      e('Máu và câu mô tả', 660, 484, 600, 114, 'ink', { t: 'Máu 8. Khi đồng đội chết, ném bom...' }),
      e('Ô combo', 1280, 76, 180, 136, 'panel', { m: 3, dy: 144, t: 'Combo 2/3', note: '3 combo gần đủ nhất của con đang chọn, đủ bộ thì sáng lên' }),
      e('Nút Lách đi', 460, 628, 340, 64, 'grey', { t: 'Lách đi', note: 'Chỉ hiện khi có Chân phải' }),
      e('Nút Vào trận', 820, 628, 280, 64, 'red', { t: 'Vào trận' }),
      e('Nút Nhịp đập', 1120, 628, 340, 64, 'grey', { t: 'Nhịp đập', note: 'Chỉ hiện khi có Trái tim' }),
      e('Dòng nhắc', 460, 694, 1000, 26, 'text', { t: 'Lý do chưa vào trận được, hoặc cách khâu', size: 18 }),
      e('Khung cửa hàng', 10, 736, 1900, 120, 'shop', { t: '' }),
      e('Thịt', 24, 744, 166, 104, 'text', { st: 'dx', t: 'Thịt 10', size: 40, note: 'Số to ngay cạnh hàng bán, thay cho chữ Cửa hàng' }),
      e('Món bán', 200, 744, 210, 104, 'part', { n: 5, dx: 218, t: 'Món: 3 Thịt' }),
      e('Nút Zombie cơ bản', 1310, 744, 186, 104, 'red', { t: 'Zombie cơ bản' }),
      e('Nút Đổi hàng', 1506, 744, 186, 104, 'grey', { t: 'Đổi hàng' }),
      e('Ô Bán lại', 1702, 744, 186, 104, 'grey', { t: 'Bán lại' }),
      e('Khung kho', 10, 864, 1900, 212, 'panel', { t: '' }),
      e('Ô kho', 20, 872, 163, 94, 'part', { n: 11, m: 2, dx: 171, dy: 102, t: 'Bộ phận', note: 'Quá 22 loại thì thu nhỏ còn 16 cột, ô rộng 110' }),
    ],
  },
  {
    id: 'tran-dau', title: 'Trận đấu', els: [
      ...battleSides,
      e('Số vòng', 460, 76, 1000, 44, 'text', { t: 'Vòng 3', size: 30 }),
      e('Nhật ký', 500, 136, 920, 440, 'text', { t: 'Nhật ký, 13 dòng cuối', note: 'Cỡ 20, dòng mới ở dưới' }),
      e('Tạm dừng, Tốc độ, Bỏ qua', 630, 616, 200, 56, 'grey', { n: 3, dx: 230, t: ['Tạm dừng', 'Tốc độ 1x', 'Bỏ qua'] }),
      e('Ô khả năng', 494, 716, 180, 100, 'ability', { n: 5, dx: 188, t: 'Khả năng', note: 'Canh giữa. Kích hoạt thì lóe sáng' }),
      inspect,
    ],
  },
  {
    id: 'sau-tran', title: 'Sau trận', els: [
      ...battleSides,
      e('Thắng hoặc thua', 460, 76, 1000, 100, 'text', { t: 'THẮNG', size: 54, note: 'Kèm số vòng ở dưới' }),
      e('Bảng số liệu', 520, 188, 900, 424, 'text', { t: 'Tên, kích hoạt, sát thương, hồi máu', note: 'Hàng cao tối đa 32, nhiều con thì thu lại' }),
      e('Nút Xem lại', 680, 626, 260, 64, 'grey', { t: 'Xem lại' }),
      e('Nút đi tiếp', 980, 626, 260, 64, 'red', { t: 'Nhặt bộ phận', note: 'Chữ đổi theo bước kế tiếp' }),
      e('Tin sau trận', 460, 702, 1000, 150, 'text', { t: 'Mở khóa, phần bị mòn, gợi ý mảnh ẩn' }),
      inspect,
    ],
  },
  {
    id: 'nhat-do', title: 'Nhặt bộ phận', els: [
      runButtons(20),
      e('Tiêu đề', 460, 20, 1000, 60, 'text', { st: 'dx', t: 'Nhặt bộ phận', size: 48, note: 'Đang ở y 70' }),
      e('Nhãn hàng bộ phận', 0, 104, 1920, 40, 'text', { st: 'dx', t: 'Chọn thêm 2 bộ phận', note: 'Đang ở y 190' }),
      e('Hàng bộ phận', 50, 156, 340, 190, 'part', { st: 'dx', n: 5, dx: 370, t: 'Bộ phận', note: '3 tới 5 món, canh giữa. Đang ở y 250' }),
      e('Nhãn hàng gen', 0, 372, 1920, 40, 'text', { st: 'dx', t: 'Chọn 1 lọ gen', note: 'Đang ở y 520' }),
      e('Hàng gen', 605, 424, 340, 190, 'part', { st: 'dx', n: 2, dx: 370, t: 'Lọ gen', note: 'Chỉ sau trận khó và trùm. Đang ở y 580' }),
      e('Nút Bỏ qua', 830, 650, 260, 60, 'grey', { st: 'dx', t: 'Bỏ qua', note: 'Đang ở y 880' }),
      ...squadStrip,
    ],
  },
  {
    id: 'kha-nang', title: 'Chọn khả năng', els: [
      runButtons(20),
      e('Tiêu đề', 460, 20, 1000, 60, 'text', { st: 'dx', t: 'Chọn một khả năng', size: 48, note: 'Đang ở y 90' }),
      e('Câu phụ', 0, 84, 1920, 36, 'text', { st: 'dx', t: 'Có tác dụng cho cả bầy đến hết run', note: 'Đang ở y 165' }),
      e('Thẻ khả năng', 290, 134, 420, 440, 'ability', { st: 'dx', n: 3, dx: 460, t: 'Bậc, tên, tác dụng, hợp với ai, tiến hóa', note: 'Màu theo bậc. Đang ở y 250' }),
      e('Nút Đổi thẻ', 600, 610, 340, 70, 'grey', { st: 'dx', t: 'Đổi thẻ (còn 2)', note: 'Đang ở y 760' }),
      e('Nút Bỏ qua', 980, 610, 340, 70, 'grey', { st: 'dx', t: 'Bỏ qua, thêm 3 Thịt', note: 'Đang ở y 760' }),
      ...squadStrip,
    ],
  },
  {
    id: 'ket-thuc', title: 'Chọn kết thúc', els: [
      runButtons(20),
      e('Tiêu đề', 0, 60, 1920, 70, 'text', { t: 'Bàn khâu mở ra lần chót', size: 48 }),
      e('Câu dẫn', 0, 135, 1920, 40, 'text', { t: 'Dịch bệnh giờ nghe lệnh máu của bạn.' }),
      e('Nút Khâu tiếp', 640, 210, 640, 80, 'red', { t: 'Khâu tiếp', note: 'Vào kết thúc Bá chủ. Ẩn đi khi đã tháo con đầu tiên' }),
      e('Câu nhắc tháo chỉ', 0, 330, 1920, 40, 'text', { t: 'Hoặc tháo chỉ: bấm vào từng con' }),
      e('Bầy để tháo', 324, 400, 200, 270, 'paper', { n: 6, dx: 212, t: 'Zombie', note: 'Tháo hết thì vào kết thúc Hi sinh' }),
    ],
  },
  {
    id: 'het-run', title: 'Hết run', els: [
      e('Tiêu đề', 0, 80, 1920, 100, 'text', { t: 'THẮNG RUN', size: 72, note: 'Hoặc Hết run, Bá chủ, Hi sinh' }),
      e('Lời kể', 0, 190, 1920, 130, 'text', { t: 'Gục ở trận nào, hoặc lời kết' }),
      e('Nhãn bầy', 0, 340, 1920, 30, 'text', { t: 'Bầy cuối cùng của bạn' }),
      e('Bầy cuối cùng', 324, 380, 160, 216, 'paper', { n: 6, dx: 212, t: 'Zombie' }),
      e('ADN của run', 0, 612, 1920, 40, 'text', { t: 'Run này được 18 ADN, bạn đang có 18 ADN' }),
      e('Nút Đánh lại trận cuối', 580, 680, 360, 76, 'grey', { t: 'Đánh lại trận cuối', note: 'Chỉ sau khi xem kết thúc. Không có nó thì Run mới nằm giữa, x 780' }),
      e('Nút Run mới', 980, 680, 360, 76, 'red', { t: 'Run mới' }),
      e('Nút Về menu', 780, 776, 360, 60, 'grey', { t: 'Về menu' }),
      e('Nút Mở khóa bộ phận', 780, 852, 360, 60, 'grey', { t: 'Mở khóa bộ phận', note: 'Mở sổ khâu xác. Ẩn khi đã mở hết' }),
    ],
  },
];

// ---------- Vẽ ----------

const FILL = { panel: '#2c2624', paper: '#d9c9a3', enemy: '#b4b9b8', red: '#6b2a25', grey: '#403834', part: '#c98b5a', ability: '#6fa3c9', shop: '#3a2c22', text: 'none', ink: 'none' };
const DARK = new Set(['paper', 'enemy', 'part', 'ability', 'ink']);
const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');

const boxesOf = el => {
  const out = [];
  for (const shift of [0, ...(el.copies ?? [])])
    for (let r = 0; r < el.m; r++)
      for (let c = 0; c < el.n; c++) {
        const i = el.byCol ? c : r * el.n + c;
        out.push({ x: el.x + shift + c * el.dx, y: el.y + r * el.dy, w: el.w, h: el.h, t: Array.isArray(el.t) ? el.t[i] : el.t ?? el.name });
      }
  return out;
};

function wrap(text, width, size) {
  const max = Math.max(3, Math.floor(width / (size * 0.56)));
  const lines = [''];
  for (const word of text.split(' ')) {
    const last = lines[lines.length - 1];
    if (last && (last + ' ' + word).length > max) lines.push(word);
    else lines[lines.length - 1] = last ? last + ' ' + word : word;
  }
  return lines;
}

export function svgOf(screen) {
  const parts = [`<rect width="1920" height="1080" fill="#1f1b1a"/>`];
  for (const el of screen.els) {
    const color = STATUS[el.st][1];
    for (const b of boxesOf(el)) {
      const dash = el.st === 'dx' ? ' stroke-dasharray="12 8"' : el.kind === 'text' ? ' stroke-dasharray="3 7"' : '';
      const quiet = el.st === 'co' ? ' stroke-opacity="0.45"' : '';
      parts.push(`<rect x="${b.x + 1}" y="${b.y + 1}" width="${b.w - 2}" height="${b.h - 2}" fill="${FILL[el.kind]}" stroke="${color}" stroke-width="${el.st === 'co' ? 2 : 4}"${dash}${quiet}/>`);
      if (!b.t) continue;
      let size = el.size ?? Math.min(24, b.h * 0.6);
      let lines = wrap(b.t, b.w - 12, size);
      while (size > 13 && (lines.length * size * 1.25 > b.h || lines.some(l => l.length * size * 0.56 > b.w))) lines = wrap(b.t, b.w - 12, --size);
      const ink = DARK.has(el.kind) ? '#2a201c' : '#eee4cf';
      const y0 = b.y + b.h / 2 - (lines.length - 1) * size * 0.62 + size * 0.35;
      const x = el.left ? b.x + 8 : b.x + b.w / 2;
      lines.forEach((l, i) => parts.push(`<text x="${x}" y="${(y0 + i * size * 1.24).toFixed(1)}" font-size="${size}" fill="${ink}" text-anchor="${el.left ? 'start' : 'middle'}">${esc(l)}</text>`));
    }
  }
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1920 1080" font-family="Segoe UI, Arial, sans-serif" font-weight="600" role="img" aria-label="Khung màn hình ${esc(screen.title)}">\n${parts.join('\n')}\n</svg>\n`;
}

export function rowsOf(screen) {
  return screen.els.map(el => {
    const count = el.n * el.m;
    const steps = [el.n > 1 && `ngang ${el.dx}`, el.m > 1 && `dọc ${el.dy}`].filter(Boolean).join(', ');
    return [el.name, `${el.x}, ${el.y}`, `${el.w} x ${el.h}`, count > 1 ? `${count} ô, bước ${steps}` : '', STATUS[el.st][0], el.note ?? ''];
  });
}

/** Báo hai vùng đè nhau hoặc vùng tràn khỏi màn hình. Vùng này nằm trọn trong vùng kia thì được. */
export function problems(screen) {
  const all = screen.els.flatMap(el => boxesOf(el).map(b => ({ ...b, name: el.name, over: el.over })));
  const bad = [];
  const inside = (a, b) => a.x >= b.x && a.y >= b.y && a.x + a.w <= b.x + b.w && a.y + a.h <= b.y + b.h;
  all.forEach((a, i) => {
    if (!inside(a, { x: 0, y: 0, w: 1920, h: 1080 })) bad.push(`${screen.title}: ${a.name} tràn màn hình`);
    for (const b of all.slice(i + 1)) {
      const hit = a.x < b.x + b.w && b.x < a.x + a.w && a.y < b.y + b.h && b.y < a.y + a.h;
      if (hit && !a.over && !b.over && !inside(a, b) && !inside(b, a)) bad.push(`${screen.title}: ${a.name} đè ${b.name}`);
    }
  });
  return bad;
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
  const doc = join(here, '..', 'UI.md');
  let md = readFileSync(doc, 'utf8');
  for (const screen of SCREENS) {
    writeFileSync(join(here, `${screen.id}.svg`), svgOf(screen));
    const table = ['| Vùng | x, y | Cỡ | Lặp | Trạng thái | Ghi chú |', '|---|---|---|---|---|---|', ...rowsOf(screen).map(r => `| ${r.join(' | ')} |`)].join('\n');
    const mark = new RegExp(`(<!-- khung:${screen.id} -->)[\\s\\S]*?(<!-- /khung -->)`);
    if (!mark.test(md)) throw new Error(`UI.md thiếu chỗ cho ${screen.id}`);
    md = md.replace(mark, (_, a, b) => `${a}\n${table}\n${b}`);
  }
  writeFileSync(doc, md);
  const bad = [...new Set(SCREENS.flatMap(problems))];
  console.log(bad.length ? bad.join('\n') : `Xong ${SCREENS.length} màn hình, không có vùng nào đè nhau.`);
}
