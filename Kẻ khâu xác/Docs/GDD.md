> Bản chép ngày 30/12/2026 từ bản gốc: https://claude.ai/artifact/VEd2fwuMQxfEG663EhSy73
> Sửa luật thì sửa ở bản gốc, file này không tự cập nhật. Sơ đồ trong bản gốc chỉ còn lại chú thích ở đây.
> Khác bản gốc: đã bỏ gen Bốn chân theo lời Phát ngày 30/12/2026, thay thưởng hệ bằng combo, thêm địch, đột biến và cho bán lại bộ phận trong kho theo lời Phát ngày 31/12/2026.
> Phần nào đã có trong code, phần nào chưa: xem `AGENTS.md`.

# GDD: Kẻ Khâu Xác

## 1. Tổng quan

**Bạn nhặt bộ phận từ kẻ thù đã hạ, khâu thành zombie của mình, rồi xem chúng tự đánh trận tiếp theo.** Tên “Kẻ Khâu Xác” và mọi con số trong tài liệu là đề xuất ban đầu, cần chỉnh qua chơi thử.

| Mục | Nội dung |
|---|---|
| Thể loại | Roguelite, tự động chiến đấu, xây đội hình |
| Góc nhìn | 2D, mỗi zombie là một lá bài khâu từ nhiều mảnh |
| Thời lượng một run | 25–30 phút |
| Vai người chơi | Người khâu xác, chỉ huy bầy quái do mình khâu để báo thù phòng thí nghiệm |
| Nền tảng | Chưa chốt |

### Trụ cột thiết kế

1. **Tự chế ra lính.** Người chơi ghép đầu, thân, tay, chân, não và gen, không mua lính có sẵn kỹ năng.
2. **Kẻ địch là nguyên liệu.** Chọn đánh ai cũng là chọn sẽ nhặt được gì.
3. **Thắng thua quyết định trước trận.** Trong trận không cần bấm gì.
4. **Luôn hiểu vì sao thua.** Mỗi đòn đánh và mỗi lần kích hoạt đều phải đọc được.

## 2. Vòng lặp

*[Vòng lặp một trận · 4 bước, khoảng 2 phút]*

### Một run

- Một run có 12 trận. Trận 4, 8 và 12 là trùm, bốc ngẫu nhiên theo từng chặng.
- Hạ trùm thứ ba là thắng run. Thua 3 trận là hết run.
- Thua trận thường: đi tiếp nhưng không được nhặt bộ phận. Thua trùm: phải đánh lại trùm đó.
- Zombie chết trong trận sẽ sống lại sau trận, nhưng một bộ phận ngẫu nhiên mất 1 độ bền.

Cứ 2 trận, trừ sau trận cuối, người chơi chọn thêm 1 trong 3 khả năng cho cả bầy.

### Giữ và mất

| Thứ | Sau mỗi trận | Khi hết run |
|---|---|---|
| Zombie và bộ phận | Giữ, độ bền không tự hồi | Mất |
| Khả năng | Giữ | Mất |
| Thịt (tiền mua hàng) | Không cộng dồn, nhận mới 10 | Mất |
| Bộ phận và cơ thể khởi đầu đã mở khóa | Giữ | Giữ |
| Năng lực gốc của nhân vật | Giữ | Giữ |

## 3. Cơ chế đánh

Trận đấu tự động, theo lượt, hai bên thay phiên ra đòn đến khi một bên chết hết. Mỗi bên có 6 ô: 3 trước, 3 sau.

### Luật

1. Hiệu ứng “khi vào trận” chạy trước, bên người chơi trước.
2. Hai bên thay phiên, mỗi lần một con hành động, theo thứ tự từ trên xuống, hàng trước rồi hàng sau. Bên người chơi đi trước. Chân và Gen có thể đổi thứ tự này.
3. Con có đầu kích hoạt theo điều kiện thì không ra đòn theo lượt, chỉ ra đòn khi điều kiện xảy ra. Đến lượt nó thì bỏ qua.
4. Đòn thường trúng hàng trước. Hàng trước chết hết thì hàng sau mới bị đánh. Não có thể đổi mục tiêu.
5. Con vừa chết được gỡ khỏi sân trước, sau đó mới chạy các hiệu ứng “khi đồng đội chết”.
6. Mỗi con chỉ được kích hoạt tối đa 5 lần mỗi vòng, để tránh lặp vô hạn.
7. Từ vòng 11, mọi con trên sân mất 1 máu cuối mỗi vòng, mỗi vòng sau mất thêm 1. Nếu hai bên cùng chết hết, tính là thua.

### Ví dụ: để mồi chết đúng lúc

Bạn có 2 Zombie mồi hàng trước (2 máu, cào 2) và 1 Y tá bom hàng sau (đồng đội chết thì ném bom, 2 sát thương lên cả hàng trước). Địch là 3 cảnh sát A, B, C hàng trước (4 máu, bắn 2).

| Bước | Diễn biến | Máu A | Máu B | Máu C |
|---|---|---|---|---|
| 1 | Mồi 1 cào A | 2 | 4 | 4 |
| 2 | A bắn chết Mồi 1 | 2 | 4 | 4 |
| 3 | Y tá bom nổ | Chết | 2 | 2 |
| 4 | Mồi 2 cào B | Chết | Chết | 2 |
| 5 | C bắn chết Mồi 2 | Chết | Chết | 2 |
| 6 | Y tá bom nổ lần nữa | Chết | Chết | Chết |

Nếu chỉ có 1 con mồi, bom chỉ nổ một lần. Y tá bom sẽ không còn đồng đội nào để kích hoạt và trận này thua.

## 4. Khâu xác

Mỗi zombie có 6 phần. Ba phần đầu là bắt buộc, ba phần sau là nâng cấp và có thể để trống.

| Phần | Quyết định | Bắt buộc |
|---|---|---|
| Đầu | Khi nào ra đòn | Có |
| Thân | Chịu được bao nhiêu | Có |
| Tay | Ra đòn gì | Có |
| Chân | Hành động nhanh hay chậm, né hay trụ | Không |
| Não | Đánh ai | Không |
| Gen | Phá một luật, kèm một tật | Không |

Với 8 đầu, 8 thân, 8 tay, 5 chân, 5 não và 9 gen, có hơn 200.000 cách ghép khi mỗi con mang tối đa 1 gen, chưa tính các bộ phận mọc thêm.

### Đầu: khi nào ra đòn

| Đầu | Kích hoạt |
|---|---|
| Đầu thường | Khi đến lượt |
| Đầu chó | Khi vào trận |
| Đầu y tá | Khi một đồng đội chết |
| Đầu lính | Khi đến lượt, riêng lượt đầu tiên ra đòn 2 lần |
| Đầu nát | Khi bị đánh trúng |
| Đầu trùm đầu | Khi chính nó chết |
| Đầu sói | Khi một kẻ địch chết |
| Đầu bác sĩ | Khi một đồng đội được hồi máu |

### Thân: chịu được bao nhiêu

| Thân | Máu | Nội tại |
|---|---|---|
| Thân gầy | 2 | Không, giá rẻ |
| Thân thường | 4 | Không |
| Thân béo | 8 | Không |
| Thân cảnh sát | 4 | Giảm 1 sát thương mỗi đòn, tối thiểu còn 1 |
| Thân y tế | 5 | Hồi 1 máu cuối mỗi vòng |
| Thân thú | 3 | Tay gây thêm 1 sát thương |
| Thân lính | 6 | Đứng hàng trước thì đỡ đòn thay con phía sau |
| Thân phân hủy | 5 | Khi chết, kẻ giết nó mất 2 máu |

### Tay: ra đòn gì

| Tay | Hiệu ứng |
|---|---|
| Tay cào | 2 sát thương lên một địch hàng trước |
| Tay bom | 2 sát thương lên cả hàng trước |
| Tay súng | 3 sát thương lên một địch hàng sau, nếu còn |
| Tay kim tiêm | Hồi 3 máu cho đồng đội ít máu nhất |
| Tay vuốt | Cào 2 lần, mỗi lần 1 sát thương |
| Tay thối | Gây 1 sát thương và làm mất 1 máu mỗi vòng, cộng dồn |
| Tay móc | Kéo một địch hàng sau lên hàng trước |
| Tay đào mộ | Gọi một Zombie mồi vào ô trống |

### Chân: nhanh hay chậm

| Chân | Hiệu ứng |
|---|---|
| Chân chó | Hành động trước mọi zombie khác trong vòng |
| Chân rết | Ra đòn thêm 1 lần ở vòng đầu tiên |
| Chân nhện | Né đòn đầu tiên trúng nó trong mỗi trận |
| Chân lò xo | Sau khi ra đòn, nhảy sang ô trước hoặc sau nó nếu ô đó trống |
| Chân cột | Thêm 3 máu, nhưng hành động cuối cùng trong vòng |

### Não: đánh ai

Không có Não thì zombie đánh theo mục tiêu mặc định của Tay. Có Não thì Não chọn mục tiêu, còn đòn trúng cả hàng sẽ trúng hàng của mục tiêu đó.

| Não | Chọn mục tiêu |
|---|---|
| Não chó săn | Địch ít máu nhất |
| Não đồ tể | Địch nhiều máu nhất |
| Não thợ săn | Địch hàng sau, nếu còn |
| Não lính | Địch mà đồng đội vừa đánh, gây thêm 1 sát thương |
| Não báo thù | Địch vừa đánh trúng phe mình |

### Gen: phá luật, kèm tật

Mỗi zombie mang tối đa 2 gen khác nhau và chịu cả hai tật. Tiêm gen thứ ba thì phải bỏ một gen cũ. Gen mọc thêm sẽ mở một ô trống, người chơi phải khâu bộ phận thứ hai vào ô đó.

| Gen | Được | Tật |
|---|---|---|
| Đa chi | Có thêm một Tay, mỗi lần ra đòn dùng cả hai | Giảm 2 máu tối đa, tối thiểu còn 1 |
| Phân đôi | Khi chết, tách thành 2 Zombie mồi nếu còn ô trống | Mỗi đòn gây ít hơn 1 sát thương, tối thiểu 1 |
| Khổng lồ | Gấp đôi máu tối đa | Hành động cuối cùng trong vòng |
| Ký sinh | Hồi máu bằng sát thương vừa gây | Mất 1 máu cuối mỗi vòng |
| Lai tạp | Combo của nó chỉ cần 2 trong 3 bộ phận | Không thể hồi máu |
| Bất ổn | Mỗi đòn gây thêm 2 sát thương | Đầu mỗi trận, Đầu biến thành một loại ngẫu nhiên trong trận đó |
| Hai đầu | Có thêm một Đầu, ra đòn khi một trong hai điều kiện xảy ra | Hai đầu cãi nhau: lần ra đòn đầu tiên mỗi vòng chọn mục tiêu ngẫu nhiên |
| Hai não | Có thêm một Não, mỗi đòn đánh vào mục tiêu của cả hai não | Mỗi đòn gây ít hơn 1 sát thương, tối thiểu 1 |
| Hai thân | Có thêm một Thân, cộng máu và nội tại của cả hai | Chiếm cả ô trước và ô sau |

### Ví dụ một con đủ 6 phần

**Y tá bom hai tay:** Đầu y tá, Thân béo, Tay bom, Chân nhện, Não thợ săn, Gen Đa chi mang thêm Tay thối. Mỗi khi đồng đội chết, nó ném bom vào **hàng sau** của địch, rồi làm một con ở đó thối rữa. Nó né được đòn đầu tiên, nhưng chỉ còn 6 máu thay vì 8.

**Chó y tá hai đầu:** Đầu chó và Đầu y tá, Thân béo, Tay bom, Gen Hai đầu. Nó ném bom ngay khi vào trận, rồi ném thêm mỗi khi đồng đội chết. Ba cảnh sát 4 máu đứng hàng trước sẽ gục hết ngay khi con mồi đầu tiên chết.

### Mở dần trong run

- **Trận 1 và 2:** chỉ có Đầu, Thân, Tay.
- **Từ trận 3:** cửa hàng bán thêm Chân.
- **Sau trùm đầu tiên:** cửa hàng bán thêm Não.
- **Gen:** không bán. Hạ trùm hoặc thắng trận khó thì chọn 1 trong 2 lọ gen.

### Combo

Một zombie gắn đủ đúng bộ Đầu, Thân, Tay thì **riêng con đó** được thưởng. Bản cấp 2 cũng tính, bộ phận hỏng thì không. Danh sách và con số là đề xuất đầu tiên.

| Combo | Đầu | Thân | Tay | Thưởng cho con đó |
|---|---|---|---|---|
| Thiện xạ | Thường | Thường | Súng | Mỗi đòn mạnh thêm 1 |
| Gai thịt | Nát | Béo | Cào | Mỗi đòn mạnh thêm 2 |
| Đội phá cửa | Lính | Cảnh sát | Bom | Chặn 2 đòn đầu tiên trúng nó |
| Ca trực cuối | Y tá | Y tế | Kim tiêm | Mỗi lần nó hồi máu, cho mình hay đồng đội, được thêm 2 |
| Chó điên | Chó | Thú | Vuốt | Đầu có điều kiện kích hoạt thì ra đòn 2 lần |
| Sói đói | Sói | Gầy | Móc | Đầu có điều kiện kích hoạt thì ra đòn 2 lần |
| Ổ dịch | Trùm đầu | Phân hủy | Thối | Địch trúng đòn mất thêm 2 máu cuối mỗi vòng |
| Phòng mổ | Bác sĩ | Lính | Cưa | Hồi máu bằng sát thương vừa gây |

### Ghép cấp

Ba bộ phận giống nhau ghép thành một bản cấp 2. Đầu cấp 2 kích hoạt thêm một lần mỗi trận, thân cấp 2 tăng 50% máu làm tròn lên, tay cấp 2 tăng 1 chỉ số.

### Tháo bộ phận

Tháo một zombie thì giữ được 2 trong 3 phần, phần còn lại hỏng. Mỗi run có 3 lượt tháo miễn phí giữ được cả ba phần.

Ba phần nói trên là Đầu, Thân và Tay. Chân và Não tháo ra vẫn còn nguyên, còn Gen thì luôn mất. Chân, Não và Gen không thuộc combo nào và không ghép cấp.

### Độ bền

Đầu, Tay, Chân và Não có độ bền từ 1 đến 3, hiện bằng các mũi chỉ trên mảnh. Thân dùng máu. Gen không có độ bền.

| Bộ phận | Độ bền |
|---|---|
| Đầu thường, Tay cào, Chân cột | 3 |
| Các Đầu, Tay và Chân còn lại | 2 |
| Mọi Não | 1 |

- **Mất độ bền khi bị địch đột biến đánh trúng:** trừ 2, đủ phá ngay phần lớn bộ phận.
- **Mất độ bền khi zombie chết:** một bộ phận ngẫu nhiên bị trừ 1.
- **Không mòn vì sử dụng.** Ra đòn nhiều không làm hỏng bộ phận, để combo kích hoạt liên tục không bị phạt.
- **Về 0 thì hỏng:** bộ phận ngừng hoạt động cho tới khi được vá, nhưng không biến mất.
- **Vá ở bàn khâu:** 1 Thịt hồi 1 độ bền. Độ bền không tự hồi, và tháo ra rồi khâu sang con khác vẫn giữ nguyên.

## 5. Địch, trùm và khả năng

Mỗi loại địch đặt ra một bài toán và rơi ra bộ phận gợi ý cách giải bài toán khác.

### Địch

| Địch | Máu | Đòn | Buộc bạn phải | Có thể rơi |
|---|---|---|---|---|
| Dân thường | 3 | Đánh 1 | Làm quen luật | Đầu thường, Thân gầy, Tay cào |
| Cảnh sát | 4 | Bắn 2 hàng trước | Đánh diện rộng | Thân cảnh sát, Tay bom |
| Thợ săn | 4 | Bắn 3 hàng sau | Bảo vệ hàng sau | Đầu chó, Đầu sói, Tay súng |
| Y tá | 3 | Hồi 2 cho đồng đội | Giết đúng mục tiêu | Đầu y tá, Tay kim tiêm |
| Lính phun lửa | 5 | 1 sát thương cả hàng trước | Hạn chế mồi yếu | Thân béo, Đầu nát |
| Lính | 6 | Bắn 3 hàng trước | Dồn sát thương | Đầu lính, Thân lính |
| Lính khiên | 6 | Đánh 1 hàng trước, đỡ đòn cho con phía sau | Phá khiên trước, hoặc đánh cả hàng | Thân cảnh sát, Thân lính |
| Đồ tể | 7 | Chém 4 vào con nhiều máu nhất | Chia máu cho nhiều con | Thân béo, Tay móc |
| Lính bắn tỉa | 4 | Bắn 3 vào con ít máu nhất | Bớt dựa vào mồi yếu | Tay súng, Đầu sói |
| Lính khử trùng | 4 | 1 sát thương cả hàng sau | Không dồn hết ra sau | Thân y tế, Đầu bác sĩ |
| Sĩ quan | 5 | Đánh 1, đồng đội đánh mạnh thêm 1 | Giết đúng mục tiêu | Đầu lính, Đầu trùm đầu |

Các bộ phận không có trong cột cuối chỉ mua được ở cửa hàng.

### Địch đột biến

Từ trận 5, phòng thí nghiệm tung ra vũ khí sinh học do chính họ nghiên cứu. Chúng chưa được tiêm máu của bạn nên bạn chưa điều khiển được. Địch đột biến **phá thẳng một bộ phận** khi đánh trúng, thay vì chỉ trừ máu, hoặc có một tài riêng.

Mỗi đòn trúng trừ 2 độ bền của đúng loại bộ phận nó nhắm. Riêng Lính tiêm tắt thẳng một gen, và gen đó tự hoạt động lại sau trận.

- **Trận 1 đến 4:** chưa có địch đột biến.
- **Trận 5 đến 8:** mỗi trận có 2 con khác nhau.
- **Trận 9 đến 12:** mỗi trận có 3 con khác nhau, và mọi đòn của địch mạnh thêm 1. Trận cuối thêm 2.

| Địch đột biến | Máu | Đòn | Phá | Cách chống |
|---|---|---|---|---|
| Lính cưa | 6 | 2 hàng trước | Tay | Gen Đa chi, Chân nhện |
| Kẻ nhai sọ | 8 | 2 hàng trước | Đầu | Gen Hai đầu, để mồi đứng trước |
| Chó gặm | 4 | 1 hàng sau | Chân | Giết sớm bằng Đầu chó |
| Kẻ hút não | 6 | 1 hàng sau | Não | Để trống ô Não ở con đứng sau |
| Lính tiêm | 5 | 1 lên zombie có nhiều gen nhất | Một gen | Chia gen cho nhiều con |
| Kẻ phun axit | 5 | 1 cả hàng trước | 1 độ bền ngẫu nhiên | Ít con ở hàng trước, giết sớm |

Các con sau không phá bộ phận mà có tài riêng:

| Địch đột biến | Máu | Đòn | Tài riêng | Cách chống |
|---|---|---|---|---|
| Xác phình | 7 | 1 hàng trước | Chết thì nổ 3 sát thương lên cả hàng trước của bạn | Để con trâu hoặc Zombie mồi ở trước |
| Song sinh | 7 | 2 hàng trước | Hành động 2 lần mỗi vòng | Tay cưa, Thân cảnh sát |
| Kẻ mọc lại | 7 | 2 hàng trước | Hồi 3 máu cuối mỗi vòng | Dồn sát thương trong một vòng |
| Mẹ ấu trùng | 7 | 1 hàng trước | Mỗi 2 vòng sinh một Ấu trùng 3 máu, đánh 1 | Giết sớm, Tay bom |
| Kẻ trườn | 5 | 3 hàng sau | Né đòn đầu tiên | Tay vuốt cào nhiều lần |

#### Mất bộ phận thì sao

| Mất | Hậu quả |
|---|---|
| Đầu | Ra đòn khi đến lượt, vào mục tiêu ngẫu nhiên |
| Tay | Chỉ còn cắn, gây 1 sát thương |
| Chân | Mất hiệu ứng, hành động cuối vòng |
| Não | Đánh theo mục tiêu mặc định của Tay |
| Gen | Mất cả lợi lẫn tật, bộ phận mọc thêm ngừng hoạt động |

Thân không bị phá, vì hết máu là chết. Con có hai bộ phận cùng loại chỉ mất một, cái còn lại vẫn hoạt động.

#### Luật công bằng

- Màn xem địch luôn báo trước con nào đột biến và nó phá phần nào.
- Mỗi con chỉ phá tối đa 1 bộ phận mỗi vòng.
- Trước khi đánh, bộ phận sắp bị phá trên lá bài rung lên.
- Hạ được địch đột biến rồi thắng trận thì chọn thêm 1 bộ phận. Lính cưa rơi ra Tay cưa, không bán ở cửa hàng: gây 2 sát thương và làm đòn của địch đó yếu đi 1 đến hết trận.

### Trùm

Mỗi run bốc ngẫu nhiên một trùm cho chặng 1 và một trùm cho chặng 2. Chặng 3 luôn là Nhà khoa học, nhưng dụng cụ ông ta mang theo thì bốc ngẫu nhiên. Mọi chỉ số là đề xuất, chờ chơi thử.

| Chặng | Trùm | Máu | Đòn | Cơ chế | Kiểm tra |
|---|---|---|---|---|---|
| 1 (trận 4) | Cảnh sát trưởng | 20 | Bắn 2 hàng trước | Mỗi 2 vòng gọi thêm một cảnh sát | Sát thương diện rộng |
| 1 (trận 4) | Giám đốc nhà xác | 20 | 2 hàng trước | Hồi 3 máu mỗi khi một zombie của bạn chết | Không lạm dụng mồi |
| 1 (trận 4) | Con đầu đàn | 20 | 2 hàng trước | Hành động 2 lần mỗi vòng, tự mất 1 máu cuối vòng | Trụ được đầu trận |
| 2 (trận 8) | Xe bọc thép | 30 | 2 cả hàng trước | Giảm 2 sát thương mỗi đòn, tối thiểu còn 0 | Đòn mạnh hoặc mất máu dần |
| 2 (trận 8) | Kẻ thả mẫu | 30 | 2 hàng sau | Mỗi 3 vòng thả một địch đột biến ngẫu nhiên | Giết nhanh |
| 2 (trận 8) | Siêu nhân lỗi | 30 | 3 hàng trước | Cứ mất 10 máu thì đổi mục tiêu: hàng trước, rồi hàng sau, rồi con nhiều máu nhất | Xếp đội hình cân bằng |
| 3 (trận 12) | Nhà khoa học | 40 | 3 hàng sau | Theo dụng cụ bốc được | Theo dụng cụ bốc được |

| Dụng cụ của Nhà khoa học | Mỗi 3 vòng | Kiểm tra |
|---|---|---|
| Vaccine | Vô hiệu đầu của một zombie | Không phụ thuộc một con chủ lực |
| Dao mổ | Trừ 1 độ bền mọi bộ phận của zombie nhiều máu nhất | Giữ độ bền, có con thay thế |
| Bình khí | Gây 1 sát thương lên cả bầy | Không dựa vào mồi ít máu |

- **Báo trước:** từ trận đầu của mỗi chặng, bản đồ đã cho thấy trùm sắp gặp, để người chơi có 3 trận chuẩn bị.
- **Không lặp:** trùm vừa gặp ở run trước không ra lại ở run này.
- **Run đầu tiên cố định:** Cảnh sát trưởng, Xe bọc thép, rồi Nhà khoa học với Vaccine, để người mới gặp đúng những kẻ có mặt trong phần mở đầu.

**Ví dụ:** bầy của bạn sống nhờ Zombie mồi chết cho Y tá bom nổ. Gặp Cảnh sát trưởng thì rất lợi, vì bom quét sạch cảnh sát được gọi thêm. Gặp Giám đốc nhà xác thì mỗi con mồi chết lại hồi cho ông ta 3 máu, trong khi bom chỉ gây 2. Bạn phải bớt mồi hoặc khâu thêm đòn mạnh trước trận 4.

### Khả năng: chọn 1 trong 3

Sau các trận 2, 4, 6, 8 và 10, người chơi chọn 1 trong 3 thẻ khả năng. Bộ phận tạo ra từng con zombie, còn khả năng đổi luật cho **cả bầy** đến hết run.

- **Bậc:** trận thường ra thẻ Thường 70%, Hiếm 25%, Sử thi 5%. Hạ trùm thì chỉ ra Hiếm 70% và Sử thi 30%.
- **Nâng cấp:** chọn lại thẻ đã có thì lên cấp 2, là cấp tối đa.
- **Hợp với bầy:** ít nhất 1 trong 3 thẻ dùng được ngay với bộ phận đang có.
- **Đổi thẻ:** mỗi run có 2 lượt đổi cả 3 thẻ. Bỏ qua thì nhận thêm 3 Thịt cho trận sau.
- **Khi thua trận thường:** vẫn được chọn, nhưng chỉ ra thẻ Thường.

| Khả năng | Bậc | Cấp 1 | Cấp 2 |
|---|---|---|---|
| Khí độc | Thường | Đòn trúng cả hàng gây thêm 1 sát thương | Thêm 2 |
| Chỉ thừa | Thường | Zombie ở ô trên cùng hàng trước có thêm 4 máu | Thêm 8 |
| Da dày | Thường | Mọi zombie có thêm 1 máu | Thêm 2 |
| Móng bẩn | Thường | Mỗi lần cào gây thêm 1 sát thương | Thêm 2 |
| Bầy đói | Hiếm | Zombie có Thân gầy ra đòn 2 lần khi đến lượt | Mỗi đòn đó gây thêm 1 sát thương |
| Tang lễ | Hiếm | Khi một zombie chết, đồng đội ít máu nhất hồi 2 máu | Hồi 4 |
| Ngòi nổ | Hiếm | Zombie chết gây 1 sát thương lên một địch hàng trước | Lên cả hàng trước |
| Xác hai lòng | Hiếm | Zombie đang có combo thêm 3 máu | Thêm 6 |
| Dậy lần nữa | Sử thi | Zombie đầu tiên chết trong trận sống lại với 1 máu | Hai con đầu tiên |
| Thần kinh chung | Sử thi | Một lần mỗi vòng, khi một đầu có điều kiện kích hoạt, zombie ô bên cạnh cũng ra đòn | Hai lần mỗi vòng |
| Khế ước máu | Sử thi | Thêm 5 Thịt mỗi trận, nhưng thua 2 trận là hết run. Chỉ ra khi chưa thua trận nào | Thêm 8 Thịt |

### Tiến hóa

Khả năng cấp 2 gặp đúng bộ phận trên sân thì tự tiến hóa ở đầu trận sau, và giữ nguyên đến hết run.

| Khả năng cấp 2 | Bộ phận cần có | Tiến hóa thành | Hiệu ứng thêm |
|---|---|---|---|
| Khí độc | Tay bom | Bom dịch hạch | Đòn trúng cả hàng còn làm địch mất 1 máu mỗi vòng |
| Ngòi nổ | Thân béo | Chuỗi xác nổ | Địch chết cũng gây 1 sát thương lên hàng trước của địch |
| Bầy đói | Tay cào | Đại đói | Mỗi địch chết gọi thêm một Zombie mồi, nếu còn ô trống |
| Dậy lần nữa | Đầu y tá | Nghĩa địa bất tử | Zombie sống lại với đầy máu |

**Ví dụ một run:** nhặt Đầu y tá và Tay bom, chọn Khí độc ở trận 2 rồi lần nữa ở trận 6. Từ trận 7, mỗi con mồi chết là cả hàng địch dính bom và mất máu dần.

## 6. Kinh tế, bản đồ và tiến triển

Mỗi trận người chơi nhận 10 Thịt, đủ cho khoảng 3 lần mua, nên luôn phải bỏ lại thứ gì đó.

### Giá

| Hành động | Giá (Thịt) |
|---|---|
| Mua một bộ phận | 3 |
| Mua Thân gầy | 1 |
| Mua một zombie cơ bản nguyên con (4 máu, cào 2) | 4 |
| Đổi toàn bộ hàng bán | 1 |
| Mua một Não | 4 |
| Vá 1 độ bền | 1 |
| Bán lại một bộ phận trong kho | nhận 1 |

Gen và bộ phận đã hỏng không bán được.

Cửa hàng bày 5 món. Run bắt đầu với 2 zombie cơ bản.

### Chọn đường

Trước mỗi trận thường, chọn 1 trong 2 điểm đến. Mỗi điểm cho thấy trước đội hình địch và loại bộ phận có thể rơi.

- **Trận thường:** nhặt 1 trong 3 bộ phận.
- **Trận khó:** địch mạnh hơn, nhặt 2 trong 4 bộ phận và chọn 1 lọ gen.
- **Trận có sự kiện:** chọn một lựa chọn may rủi trước khi đánh, ví dụ hy sinh một zombie để lấy một bộ phận cấp 2.

### Tiến triển giữa các run

- Mỗi trận thắng cho 1 ADN, mỗi trùm cho 3 ADN. ADN dùng để mở khóa, không tăng chỉ số.
- Mở khóa bộ phận và khả năng mới, để run sau có thêm cách ghép.
- Mở khóa cơ thể khởi đầu mới bằng thành tích trong run, không tốn ADN.
- Thắng run thì mở cấp khó tiếp theo.

### Cơ thể khởi đầu

Mỗi run bạn tỉnh dậy trong một thân xác khác. Vẫn là bạn, vì ý thức nằm trong máu, nhưng mỗi cơ thể có đồ mang sẵn và một luật riêng. Đầu run, bãi xác bày 2 cơ thể ngẫu nhiên trong số đã mở, bạn chọn 1. Chỉ số là đề xuất, chờ chơi thử.

| Cơ thể | Mang sẵn | Luật riêng | Mở khóa |
|---|---|---|---|
| Người đào mộ | Không | Không, dành cho người mới | Có sẵn |
| Lính cứu hỏa | 1 Tay bom | Mỗi trận chỉ nhận 8 Thịt | Hạ một trùm chặng 1 |
| Bác sĩ điên | Không | Chỉ có 3 ô, mỗi zombie có 2 tay | Hạ một trùm chặng 2 |
| Người nuôi thú | 1 Đầu chó | Cửa hàng chỉ bày 4 món | Thắng một run |
| Y tá trực đêm | 1 Đầu y tá | 1 Thịt vá được 2 độ bền, nhưng mọi zombie ít hơn 1 máu, tối thiểu còn 1 | Tìm được một mảnh ẩn |
| Võ sĩ | 1 Tay vuốt | Zombie ở ô trên cùng hàng trước ra đòn thêm 1 lần mỗi vòng, nhưng chỉ có 5 ô | Thắng run với 2 cơ thể khác nhau |

Cơ thể nào cũng bắt đầu với 2 zombie cơ bản. Đồ mang sẵn nằm trong kho, khâu vào con nào cũng được.

**Ví dụ:** Lính cứu hỏa có Tay bom ngay trận 1, khâu vào một zombie cơ bản là quét được cả hàng trước. Đổi lại, 8 Thịt chỉ đủ mua 2 bộ phận mỗi trận thay vì 3.

## 7. Giao diện, hình ảnh và âm thanh

Mọi zombie phải đọc được bằng mắt: nhìn đầu biết khi nào nó ra đòn, nhìn tay biết nó làm gì.

### Màn hình

- **Bàn khâu:** kho bộ phận, cửa hàng, 6 ô đội hình và đội hình địch nằm trên cùng một màn hình.
- **Mô tả thành câu:** mỗi zombie hiện một câu, ví dụ “Khi đồng đội chết, gây 2 sát thương lên cả hàng trước”.
- **Trận đấu:** nút tốc độ 1x, 2x, tạm dừng và bỏ qua.
- **Sau trận:** bảng sát thương từng con, số lần kích hoạt và nút xem lại.

**Chọn khả năng:** 3 thẻ lớn, màu theo bậc. Thẻ ghi rõ zombie nào trong bầy được lợi và bộ phận cần có để tiến hóa.

**Thao tác khâu:** kéo mảnh vào lá bài, ô hợp lệ sáng lên, máu và câu mô tả đổi ngay khi rê, thả ra là khâu. Khi khâu chỉ phóng to một lá. Trong trận, lá bài thu nhỏ, chạm vào mới mở đầy đủ.

### Hình ảnh và âm thanh

- Mỗi zombie là một lá bài hình cơ thể: Não trên đỉnh, rồi tới Đầu, Thân ở giữa, Tay hai bên, Chân ở dưới. Mỗi bộ phận là một mảnh giấy, nối với nhau bằng đường chỉ đỏ.
- Gen không phải là một mảnh. Nó làm **cả lá bài biến dạng**: Hai đầu mọc thêm mảnh Đầu nằm cạnh đầu cũ, Đa chi mọc thêm mảnh Tay, Hai thân kéo lá bài dài gấp đôi, Khổng lồ phóng to lá bài, Bất ổn làm lá bài rung và đổi màu.
- Không cần họa sĩ: dùng biểu tượng một màu trên nền giấy cũ, mỗi bộ phận một biểu tượng, tổng cộng 45, tính cả Tay cưa. Ghi nguồn tác giả theo giấy phép của bộ biểu tượng.
- Chuyển động làm bằng code: lá bài lao tới khi đánh, rung khi trúng đòn, đứt chỉ và rách thành từng mảnh khi chết.
- Khi kích hoạt, mảnh Đầu sáng lên trước rồi mảnh Tay ra đòn, để thấy rõ vì sao nó đánh.
- Mỗi loại kích hoạt có một âm thanh riêng, để chuỗi combo nghe được.

## 8. Bản thử đầu tiên

Bản thử chỉ trả lời một câu hỏi: khâu xác có đủ vui để muốn chơi lại ngay không?

- **Có:** 5 đầu, 5 thân, 5 tay, 3 chân, 3 gen (Hai đầu, Đa chi, Khổng lồ), 6 trận thường, 1 trùm, cửa hàng, nhặt bộ phận, 6 khả năng cấp 1 chọn sau trận 2, 4 và 6.
- **Chưa có:** combo, ghép cấp, Não, độ bền, địch đột biến, khả năng cấp 2, tiến hóa, chọn đường, mở khóa, trùm ngẫu nhiên, cơ thể khởi đầu.
- **Đạt khi:** người chơi thử tự bắt đầu run thứ hai, và giải thích được vì sao mình thua.

### Rủi ro

| Rủi ro | Cách xử lý |
|---|---|
| Trận khó hiểu khi nhiều hiệu ứng nổ cùng lúc | Chạy từng hiệu ứng một, có tạm dừng và bảng sau trận |
| Một tổ hợp thắng mọi trận | Giới hạn 5 lần kích hoạt mỗi vòng, trùm khắc chế từng lối chơi |
| Không nhặt được mảnh cần thiết | Cho thấy trước loại bộ phận rơi, có đổi hàng |
| Người chơi chán khi chỉ ngồi xem | Giữ trận 20–40 giây, có tăng tốc và bỏ qua |
| Sáu phần trên sáu zombie là quá nhiều thứ để nhớ | Ba phần được để trống, mở dần trong run, mỗi lá bài tự ghép thành một câu mô tả |

### Câu hỏi còn mở

- Tháo zombie có làm hỏng một phần không, hay cho tháo tự do?
- Làm cho máy tính, điện thoại hay cả hai?
- Dùng Godot hay Unity?
- Giữ tên “Kẻ Khâu Xác” hay đổi?

## 9. Cốt truyện và Năng lực gốc

Bạn là một người khâu xác bị đem ra thí nghiệm, bị vứt đi vì tưởng thất bại, rồi tự khâu mình và dựng bầy quái để báo thù. **Cốt truyện dưới đây đã chốt tạm.**

### Cốt truyện

#### 1. Thế giới

Một phe bác sĩ bí mật chế vũ khí sinh học và tạo ra nhiều loài đột biến. Tham vọng của họ là ghép phần mạnh nhất của từng loài thành **siêu nhân loại**. Nhưng các mảnh ghép không chịu nghe nhau, nên siêu nhân nào cũng phát điên rồi tan rã. Họ cần một loại máu thống nhất được mọi bộ phận.

#### 2. Những cái xác thiếu

Thí nghiệm cần rất nhiều xác. Họ tuồn các mẫu hỏng ra ngoài giết người, rồi lấy cớ đó để thu xác. Bộ phận tốt bị cắt đi, phần còn lại mới chuyển tới nhà xác.

Bạn là người khâu xác ở đó. Bạn nhận ra xác nào cũng thiếu một phần, mà vết cắt lại quá gọn để là vết cắn. Bạn lần theo và tìm ra họ. Cảnh sát trưởng, người của họ, bắt bạn trước khi bạn kịp nói với ai.

#### 3. “Thất bại”

Đằng nào cũng phải bịt miệng, họ thử luôn huyết thanh mới trên bạn. Tim bạn ngừng đập. Nhà khoa học ghi hai chữ “thất bại”, rồi họ phân xác bạn để thí nghiệm. Phần còn lại bị Xe bọc thép chở ra bãi xác.

#### 4. Tỉnh dậy

Họ đã tạo ra đúng loại máu mình cần mà không biết. Ý thức của bạn hòa vào máu, máu nhiễm sang các mảnh xác quanh đó, và chúng cử động theo ý bạn. Bạn dùng nghề cũ khâu cho mình một cơ thể tạm. Bạn vẫn nhớ rõ từng kẻ đã hại mình.

#### 5. Báo thù

Cơ thể đó quá yếu để tự đánh, nên bạn khâu xác thành quái. Con nào cũng mang máu bạn và nghe lệnh bạn. Bạn dẫn bầy đánh qua tay chân của phe bác sĩ, rồi tới Nhà khoa học. Mỗi lần gục, máu còn ở bãi xác lại dựng bạn dậy trong một cơ thể khác.

Phe kia tung các loài đột biến ra chặn, chuyên phá bộ phận bạn đã khâu. Rải rác trên đường là những phần cơ thể thật của bạn. Tìm được phần nào, bạn mạnh lên từ lần sau.

#### 6. Hai người khâu xác

Lần đầu bị bạn đánh bại, Nhà khoa học trốn thoát. Ông ta hiểu ra “thất bại” năm xưa là thành công duy nhất của mình, nên tự tiêm huyết thanh. Khi bạn tìm tới, ông ta đã khâu xác hai trùm trước thành đệ và sai chúng đánh bạn. Nhưng ông ta chỉ biết cắt, không biết khâu. Đệ của ông ta bung chỉ, còn bầy của bạn thì đứng vững.

#### 7. Lựa chọn cuối

Kẻ chủ mưu đã chết, nhưng mầm bệnh từ các mẫu hỏng đã lan thành dịch. Máu bạn thống nhất được mọi thứ, kể cả nó. Bạn thành bá chủ, hoặc hi sinh để dập dịch.

### Những kẻ phải trả giá

Mỗi run bạn gặp một nhóm trùm khác nhau, nhưng ai cũng có phần trong tội ác.

| Trùm | Vai trong truyện |
|---|---|
| Cảnh sát trưởng | Bắt bạn giao cho phòng thí nghiệm |
| Giám đốc nhà xác | Ký giấy thu xác và làm ngơ những cái xác thiếu |
| Con đầu đàn | Mẫu hỏng đầu tiên bị tuồn ra ngoài giết người |
| Xe bọc thép | Chở bạn ra bãi xác và bịt đầu mối |
| Kẻ thả mẫu | Đem các mẫu hỏng thả vào thành phố |
| Siêu nhân lỗi | Bản ghép gần thành công nhất, đã phát điên |
| Nhà khoa học | Cầm dao, và ghi hai chữ “thất bại” |

Cửa hàng trong game là bãi xác, nơi bạn bới tìm bộ phận giữa hai trận. Thịt là thứ dùng để nuôi mảnh ghép.

### Năng lực gốc

5 bộ phận của nhân vật là **mảnh ẩn** trong các run. Tìm được một mảnh thì mở một năng lực, dùng từ run sau và giữ mãi, kể cả khi run đó thua. Mảnh ẩn không bắt buộc: không tìm mảnh nào vẫn đi hết truyện được.

| Bộ phận | Năng lực | Tác dụng |
|---|---|---|
| Tay trái | Tháo khéo | Mỗi trận được tháo một zombie mà không hỏng phần nào |
| Tay phải | Vá nhanh | Mỗi trận vá miễn phí 1 độ bền |
| Chân trái | Dò đường | Chọn 1 trong 3 điểm đến thay vì 2 |
| Chân phải | Lách đi | Mỗi run một lần, đổi đội hình địch của trận thường sắp tới |
| Trái tim | Nhịp đập | Trước mỗi trận chọn một zombie, nó sống lại một lần với nửa máu |

#### Đề xuất, chưa chốt: mảnh ẩn nằm ở đâu

Mỗi mảnh gắn với một loại trận và một điều kiện. Tìm theo thứ tự nào cũng được.

| Bộ phận | Nơi giấu | Cách tìm |
|---|---|---|
| Tay trái | Trận có sự kiện | Chọn hy sinh một zombie |
| Tay phải | Trận khó | Thắng mà không zombie nào chết |
| Chân trái | Trùm chặng 1 bất kỳ | Hạ trong 5 vòng |
| Chân phải | Trùm chặng 2 bất kỳ | Hạ bằng mất máu dần, không phải bằng đòn đánh |
| Trái tim | Nhà khoa học, trận 12 | Chỉ mang tối đa 4 zombie vào trận |

**Gợi ý cho người chơi:** trận còn giấu mảnh có một sợi chỉ đỏ đứt ở màn xem địch. Đánh qua mà chưa tìm ra thì bãi xác hiện một câu gợi ý về điều kiện.

### Trận cuối

**Trận cuối là hai người khâu xác đấu bầy với nhau.** Nhà khoa học đã tự tiêm huyết thanh từ trước. Bạn hạ hai trùm nào ở trận 4 và 8 của run này thì ông ta khâu xác đúng hai trùm đó thành đệ. Mục đích của bạn là báo thù.

**Cách mở****:** lần đầu thắng run, Nhà khoa học trốn thoát. Từ run sau, hạ ông ta ở trận 12 thì bàn khâu mở thêm một lượt, rồi vào trận 13. Thua trận 13 vẫn tính là thắng run, và run sau được thử lại.

Bầy vẫn tự đánh theo luật thường. Mọi con số và luật riêng dưới đây là đề xuất, cần chơi thử.

| Địch | Ô | Máu | Đòn | Nét giữ lại từ trùm cũ |
|---|---|---|---|---|
| Đệ từ Cảnh sát trưởng | Trước | 10 | Bắn 2 hàng trước | Vòng 3 gọi thêm một cảnh sát, một lần |
| Đệ từ Giám đốc nhà xác | Trước | 10 | 2 hàng trước | Hồi 2 máu mỗi khi một zombie của bạn chết |
| Đệ từ Con đầu đàn | Trước | 10 | 1 hàng trước | Hành động 2 lần mỗi vòng |
| Đệ từ Xe bọc thép | Trước | 15 | 1 cả hàng trước | Giảm 1 sát thương mỗi đòn, tối thiểu còn 1 |
| Đệ từ Kẻ thả mẫu | Trước | 15 | 1 hàng sau | Vòng 3 thả một Chó gặm, một lần |
| Đệ từ Siêu nhân lỗi | Trước | 15 | 2, đổi giữa hàng trước và hàng sau mỗi vòng | Không |
| Nhà khoa học | Sau | 25 | 3 hàng sau | Không dùng dụng cụ của trận 12 |

Trận nào cũng chỉ có hai đệ: một từ chặng 1, một từ chặng 2.

- **Khâu lại đệ:** cuối vòng 3, 6 và 9, ông ta dựng dậy một đệ đã gục với nửa máu. Mỗi đệ chỉ được khâu lại một lần.
- **Rút máu đệ:** ông ta hết máu mà còn đệ đứng thì một đệ gục thay, ông ta đứng lại với đúng số máu còn lại của đệ đó.
- **Thắng khi:** ông ta hết máu và không còn đệ nào đứng.

**Ví dụ:** ông ta còn 3 máu, chỉ còn Đệ từ Xe bọc thép đứng với 8 máu. Tay súng bắn trúng ông ta, đệ gục thay và ông ta đứng lại với 8 máu. Nếu bầy hạ đệ đó trước, phát súng ấy đã kết thúc trận.

Vì vậy người chơi phải chọn trước trận: khâu Não thợ săn để đánh thẳng hàng sau, hay dọn đệ trước cho chắc.

### Hai kết thúc

Game có hai kết thúc, đều diễn ra sau khi hạ Nhà khoa học ở trận cuối.

|  | Bá chủ | Hi sinh |
|---|---|---|
| **Nhân vật làm gì** | Khâu Nhà khoa học vào bầy, rồi để máu lan khắp thế giới | Gọi hết máu và mầm bệnh về mình, rồi tự thiêu |
| **Thế giới** | Mọi sinh vật thành một ý thức, là bạn | Dịch chấm dứt, nhà xác lại nhận những cái xác nguyên vẹn |
| **Cái giá** | Hoàn thành giấc mơ của kẻ đã giết mình, và không còn ai để trò chuyện | Không ai biết người đã cứu họ là ai |

#### Vì sao hi sinh dập được dịch

- **Dịch từ đâu ra:** từ các mẫu đột biến hỏng mà phòng thí nghiệm tuồn ra ngoài. Người bị chúng giết đứng dậy, không nghe lệnh ai.
- **Vì sao nhân vật dập được dịch:** hạ Nhà khoa học xong, nhân vật đưa máu mình vào mọi xác nhiễm. Từ lúc đó, cả dịch bệnh nghe lệnh một người.
- **Hi sinh bằng cách nào:** ý thức nằm trong máu, nên tim ngừng chưa đủ chết. Nhân vật gọi hết máu về một cơ thể, kéo theo cả mầm bệnh, rồi tự thiêu.

#### Cách vào mỗi kết thúc

Sau trận cuối, bàn khâu mở ra lần chót với hai lựa chọn:

- **Khâu tiếp:** khâu xác Nhà khoa học thành con quái cuối cùng của bầy, vào kết thúc Bá chủ.
- **Tháo chỉ:** người chơi tháo chỉ từng con trong bầy, máu của nó chảy về nhân vật. Con cuối cùng nằm xuống thì nhân vật tự thiêu, vào kết thúc Hi sinh.

Xem xong một kết thúc, người chơi có thể đánh lại trận cuối để xem kết thúc kia.
