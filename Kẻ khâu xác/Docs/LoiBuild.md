# Các lối build của Kẻ Khâu Xác

> Đo ngày 30/12/2026 trên code luật lúc 8:57 sáng (`Battle.cs` 8:46, `Enemies.cs` 8:52, `Run.cs` 8:57), **trước** đợt thêm tiến hóa và các đầu, thân, tay, chân, gen còn lại. Sau đợt đó phải đo lại.
> Ngày 31/12/2026 thưởng hệ đã được thay bằng combo trên từng zombie (mục Combo trong `GDD.md`). Mọi chỗ dưới đây nói về hệ Thối rữa, Quân đội, Y tế, Thú hoang không còn đúng, các lối 2, 4, 7, 8 và 9 yếu đi, số chưa đo lại.
> Đây là bản thiết kế để bàn, không phải luật. Luật nằm ở `GDD.md`.

Cách đọc: **[Đo]** là số chạy từ mô phỏng. **[Đoán]** là suy luận, chưa kiểm chứng.

## 1. Kết luận trước

1. **Có 10 lối chơi khác nhau, nhưng hiện chưa cần theo lối nào cũng thắng.** Bot chỉ gom mảnh khỏe, không theo lối, thắng 97% run. [Đo]
2. **Đầu lính đang mạnh hơn mọi đầu có điều kiện.** Thay Đầu chó, Đầu nát hay Đầu y tá bằng Đầu lính hoặc Đầu thường thì bầy còn mạnh lên. Vậy các combo "khi chết", "khi bị đánh", "khi vào trận" chưa được trả công. [Đo]
3. **Khí độc và Tay bom có mặt ở quá nhiều lối.** Bỏ Khí độc thì sáu lối dùng nó yếu đi 25 đến 49%. [Đo]
4. **Chặng 1 và Xe bọc thép là chỗ khó nhất.** Qua trận 8, gần như bầy nào cũng thắng. [Đo]
5. **Gen Hai đầu là chìa khóa của các đầu có điều kiện.** Ghép thêm Đầu lính làm Vồ đầu trận mạnh lên 84%, Mồi nổ mạnh gấp đôi. [Đo]

## 2. Bảng tóm tắt

| Lối | Mảnh lõi | Thắng run | Số trận thua mỗi run | Sức trước trận 4 | Trước trận 8 | Trước trận 12 |
|---|---|---|---|---|---|---|
| 1. Mồi nổ | Đầu y tá, Tay bom, Thân gầy | 72% | 1,65 | 1,0 | 1,5 | 2,5 |
| 2. Vồ đầu trận | Đầu chó, Tay bom | 68% | 1,44 | 1,2 | 2,0 | 2,3 |
| 3. Gai phản đòn | Đầu nát, Thân béo, Khổng lồ | 97% | 0,73 | 1,5 | 3,2 | 2,1 |
| 4. Trung đội | Đầu lính, Tay bom, Thân cảnh sát | 96% | 0,56 | 1,7 | 2,8 | 3,5 |
| 5. Bầy đói | Thân gầy, Tay vuốt, thẻ Bầy đói | 67% | 1,95 | 0,8 | 1,6 | 3,4 |
| 6. Vuốt xé | Tay vuốt, thẻ Móng bẩn, Đa chi | 96% | 0,90 | 0,8 | 1,7 | 3,4 |
| 7. Bệnh xá | Thân y tế, Tay kim tiêm, Khổng lồ | 70% | 1,63 | 0,7 | 4,0 | 3,6 |
| 8. Thối rữa câu giờ | Thân béo, Tay kim tiêm, hệ Thối rữa | 84% | 1,32 | 0,9 | 2,0 | 1,7 |
| 9. Bắn tỉa | Tay súng, Đầu lính, Đa chi | 100% | 0,10 | 1,9 | 1,5 | 1,4 |
| 10. Một con gánh | Khổng lồ, Đầu nát, Chỉ thừa | 83% | 1,10 | 1,6 | 2,6 | 2,2 |
| Không theo lối | Mảnh nào khỏe thì lấy | 97% | 0,67 | – | – | – |

- **Thắng run:** bot chơi 300 run bằng Người đào mộ, mua và nhặt theo lối đó.
- **Sức:** bầy mẫu ở mục 3 còn thắng khi máu địch nhân lên bao nhiêu lần. 1,0 là vừa đủ, 2,0 là thắng cả khi địch trâu gấp đôi, dưới 1,0 là thua nhiều hơn thắng.

Hai cột đo hai thứ khác nhau. Bắn tỉa thắng 100% run vì khỏe sớm và dễ gom, dù trần sức mạnh thấp nhất. Bầy đói thì ngược lại: chết sớm, nhưng ai qua được chặng 1 sẽ rất mạnh.

## 3. Từng lối

Bầy mẫu là bầy lúc trước trận 12. Hàng trước viết trước, hàng sau viết sau.

### 1. Mồi nổ
*Cho lính yếu chết để bom nổ.*

- **Bầy mẫu:** 3 con Đầu thường + Thân gầy + Tay cào. Sau: 3 con Đầu y tá + Thân béo + Tay bom, gen Đa chi thêm Tay bom, Chân nhện.
- **Thẻ:** Khí độc, Ngòi nổ, Dậy lần nữa.
- **Vì sao ăn khớp:** một con chết thì cả ba Y tá cùng ném. Dậy lần nữa cho con mồi chết hai lần, tức là nổ thêm một lượt.
- **Ví dụ:** 2 mồi và 1 Y tá bom hạ được 3 cảnh sát ngay vòng 1. Bớt 1 mồi là thua.
- **Mạnh trước:** đội đông máu vừa ở chặng 2 và 3. **Yếu trước:** Giám đốc nhà xác và Con đầu đàn (sức 0,7), Xe bọc thép (0,8). [Đo]
- **Điểm yếu thật:** mồi chết hết thì Y tá đứng im. Đổi mồi sang Thân béo chỉ làm yếu đi 9%, nên con mồi hiện chưa quan trọng như ý đồ. [Đo]
- **Biến hóa:** gen Hai đầu (Y tá + Lính) nâng sức từ 2,5 lên 5,1 [Đo]. Tay đào mộ gọi thêm mồi, Phân đôi cho mồi chết ba lần, Đầu trùm đầu cho chính con mồi nổ [Đoán].

### 2. Vồ đầu trận
*Dọn sạch địch trước khi vòng 1 bắt đầu.*

- **Bầy mẫu:** 2 con Đầu thường + Thân béo + Tay bom, 1 Chó bom. Sau: 3 Chó bom. Ba trong bốn con chó có Đa chi thêm Tay bom.
- **Thẻ:** Khí độc, Dậy lần nữa, Da dày.
- **Vì sao ăn khớp:** đủ 3 bộ phận Thú hoang thì "khi vào trận" chạy hai lần.
- **Ví dụ:** 3 Đầu chó, trong đó 2 con cầm Tay bom, có Khí độc cấp 1. Mỗi quả 3 sát thương, ném 2 lần, 2 con: cả hàng trước mất 12 máu. Lính chặng 2 có 11 máu nên chết hết trước vòng 1.
- **Mạnh trước:** mọi trận thường, Kẻ thả mẫu (2,3). **Yếu trước:** Xe bọc thép (0,9, bot thua 77%), Con đầu đàn (0,9). [Đo]
- **Điểm yếu thật:** ném xong là hết việc. Trùm sống qua loạt đầu thì đám chó chỉ còn chịu đòn.
- **Biến hóa:** Hai đầu (Chó + Lính) nâng 2,3 lên 4,3 [Đo]. Tay thối để loạt đầu còn gây mất máu dần, Tay móc kéo hàng sau lên cho bom [Đoán].

### 3. Gai phản đòn
*Càng bị đánh càng đánh trả.*

- **Bầy mẫu:** 3 con Đầu nát + Thân béo + Tay bom + Chân cột + Khổng lồ, hai con thêm Đa chi. Sau: 3 con Thân y tế + Tay kim tiêm.
- **Thẻ:** Khí độc, Chỉ thừa, Da dày.
- **Vì sao ăn khớp:** Khổng lồ và Chân cột bắt đi cuối vòng, nhưng Đầu nát không cần lượt nên **tật thành vô hại**. Mỗi con có 22 máu, tức là nhiều lần bị đánh hơn.
- **Ví dụ:** với Khí độc cấp 1, mỗi lần trúng đòn nó ném trả 3 lên cả hàng. Ba cảnh sát 4 máu bắn hai phát là chết cả ba.
- **Mạnh trước:** đội khó (4,8), Xe bọc thép (2,7). **Yếu trước:** Nhà khoa học mang Bình khí (1,1), vì khí không phải đòn đánh nên không kích hoạt Đầu nát. [Đo]
- **Điểm yếu thật:** địch bắn hàng sau thì gai đứng nhìn. Đổi Đầu nát thành Đầu thường lại mạnh gấp đôi. [Đo]
- **Biến hóa:** Hai đầu (Nát + Lính) nâng 2,0 lên 3,6 [Đo]. Thân lính đỡ đòn thay hàng sau là mảnh hợp nhất, Ký sinh cho gai tự hồi [Đoán].

### 4. Trung đội
*Bắn hai loạt ở lượt đầu, có giáp chặn đòn đầu.*

- **Bầy mẫu:** 3 con Đầu lính + Thân cảnh sát + Tay bom. Sau: 3 con Đầu lính + Thân thường + Tay bom, Đa chi thêm Tay bom.
- **Thẻ:** Khí độc, Da dày, Dậy lần nữa.
- **Vì sao ăn khớp:** Đầu lính, Thân cảnh sát, Tay bom, Tay súng đều thuộc Quân đội, nên mảnh nào cũng góp vào hệ. Hệ này cho cả bầy chặn đòn đầu tiên.
- **Ví dụ:** Lính bom có Khí độc cấp 1 gây 6 lên cả hàng trước ở lượt đầu. Hai con là 12, đủ hạ hàng Lính 11 máu.
- **Mạnh trước:** gần như tất cả, nhất là đội thường chặng 3 (5,8). **Khó nhất:** Con đầu đàn (1,3), Giám đốc (1,4), Xe bọc thép (1,6), nhưng vẫn thắng. [Đo]
- **Nhận xét:** đây là lối chuẩn để so các lối khác, và đang hơi quá tốt vì không có điểm yếu rõ.
- **Biến hóa:** thêm Chân nhện để chặn hai đòn đầu, 3,5 lên 4,2. Não lính dồn mục tiêu, 3,5 lên 3,7 [Đo]. Chân rết cho loạt đầu thứ ba [Đoán, dễ quá tay].

### 5. Bầy đói
*Nhiều con mỏng, đánh rất nhiều lần.*

- **Bầy mẫu:** 3 con Đầu thường + Thân gầy + Tay vuốt + Chân nhện. Sau: 3 con Đầu lính + Thân gầy + Tay vuốt + Chân chó + Não chó săn.
- **Thẻ:** Bầy đói, Móng bẩn. Cả hai đều cần cấp 2.
- **Vì sao ăn khớp:** Bầy đói nhân đôi số lần đánh, Tay vuốt nhân đôi số lần cào, Móng bẩn cộng vào **từng** lần cào.
- **Ví dụ:** Thân gầy + Tay vuốt thường gây 2 mỗi lượt. Có Bầy đói và Móng bẩn cấp 1 thì gây 8, cả hai cấp 2 thì gây 16.
- **Mạnh trước:** chặng 3 và trận cuối (3,0). **Yếu trước:** cả chặng 1 (Giám đốc 0,6, Con đầu đàn 0,7), Xe bọc thép (0,8). [Đo]
- **Điểm yếu thật:** thiếu thẻ thì không có lối này. Bỏ Bầy đói là mất 57% sức. [Đo]
- **Biến hóa:** Đại đói (tiến hóa) gọi thêm mồi, Thân thú thay Thân gầy để đỡ phụ thuộc thẻ, Lai tạp để kèm thêm hệ [Đoán].

### 6. Vuốt xé
*Ít con hơn nhưng con nào cũng dày, cào liên tục một mục tiêu.*

- **Bầy mẫu:** 3 con Đầu thường + Thân béo + Tay vuốt. Sau: 3 con Đầu lính + Thân béo + Tay vuốt + Chân chó, Đa chi thêm Tay vuốt, hai con có Não chó săn.
- **Thẻ:** Móng bẩn, Da dày, Dậy lần nữa.
- **Vì sao ăn khớp:** Đa chi và Tay vuốt cho 4 lần cào, Móng bẩn cộng vào cả 4. Chân chó cho cào trước khi địch kịp đánh.
- **Ví dụ:** hai Tay vuốt với Móng bẩn cấp 2 gây 12 mỗi lượt, lượt đầu có Đầu lính là 24. Không có thẻ thì chỉ 4 và 8.
- **Mạnh trước:** chặng 3, trận cuối (3,0). **Yếu trước:** chặng 1 (Giám đốc 0,6) và Xe bọc thép (0,9) khi chưa đủ Móng bẩn. [Đo]
- **Điểm yếu thật:** mất Móng bẩn là mất 64% sức. Não chó săn không giúp thêm gì. [Đo]
- **Biến hóa:** Bất ổn cộng 2 mỗi đòn sẽ nhân với từng lần cào, cần canh kỹ. Ký sinh để tự hồi, Đầu sói để cào dây chuyền [Đoán].

### 7. Bệnh xá
*Không cho con khổng lồ chết.*

- **Bầy mẫu:** 1 con Thân béo và 2 con Thân y tế, đều Đầu thường + Tay bom + Chân cột + Khổng lồ. Sau: 2 con Thân y tế + Tay kim tiêm, 1 con Thân y tế + Tay bom.
- **Thẻ:** Chỉ thừa, Khí độc, Da dày.
- **Vì sao ăn khớp:** hệ Y tế cộng 1 vào **mỗi lần** hồi, kể cả hồi cuối vòng của Thân y tế. Con đỡ đòn có 22 máu, nên máu hồi ít bị thừa.
- **Ví dụ:** hai Tay kim tiêm cấp 1 hồi 4 + 4 = 8 máu mỗi vòng. Cảnh sát trưởng và hai cảnh sát chỉ gây 6.
- **Mạnh trước:** Xe bọc thép (2,9) và mọi trận chặng 2, là lối khỏe nhất ở tầm này. **Yếu trước:** chặng 1 (0,7), khi chưa có Khổng lồ và hồi máu nhiều hơn sát thương. [Đo]
- **Điểm yếu thật:** từ vòng 11 mọi con tự mất máu, nên vẫn phải có bom.
- **Biến hóa:** Đầu bác sĩ biến mỗi lần hồi thành một đòn đánh, là mảnh làm nên bản nâng cấp của lối này. Tang lễ nối nó với Mồi nổ [Đoán].

### 8. Thối rữa câu giờ
*Đứng vững và để địch tự cạn máu.*

- **Bầy mẫu:** Đầu nát + Thân béo + Tay cưa, Đầu thường + Thân béo + Tay cưa, Đầu thường + Thân béo + Tay cào, cả ba có Chân cột + Khổng lồ. Sau: 3 con Thân y tế + Tay kim tiêm.
- **Thẻ:** Da dày, Chỉ thừa, Dậy lần nữa.
- **Vì sao ăn khớp:** hệ Thối rữa rút 1 máu của **mọi** địch cuối vòng, bỏ qua giáp và né. Mảnh lõi Thân béo lại chính là mảnh trâu nhất.
- **Ví dụ:** 6 địch đứng 10 vòng thì mất tổng cộng 60 máu mà bạn chưa cần đánh.
- **Mạnh trước:** Siêu nhân lỗi (2,3), đội thường chặng 2 (2,8). **Yếu trước:** trận cuối (1,0), Xe bọc thép chỉ vừa đủ (1,0, trung bình 15 vòng). [Đo]
- **Điểm yếu thật:** 1 máu mỗi vòng cố định trong khi địch chặng 3 có thêm 14 máu. Đổi tay sang bom là khỏe hơn, 1,7 lên 2,5. [Đo]
- **Công dụng riêng:** hạ trùm chặng 2 bằng mất máu dần thì tìm được Chân phải.
- **Biến hóa:** Tay thối cộng dồn, Thân phân hủy phạt kẻ giết nó, Bom dịch hạch (tiến hóa) nối với các lối dùng bom [Đoán].

### 9. Bắn tỉa
*Bỏ qua hàng trước, giết thứ nguy hiểm ở sau.*

- **Bầy mẫu:** 2 con Thân cảnh sát + Tay cào, 1 con Thân béo + Tay cào, đều có Chân nhện. Sau: 3 con Đầu lính + Tay súng + Não chó săn, Đa chi thêm Tay súng.
- **Thẻ:** Da dày, Chỉ thừa, Dậy lần nữa.
- **Vì sao ăn khớp:** Tay súng có 3 sát thương, cao nhất trong các tay, và thuộc Quân đội nên dễ có giáp cho hàng trước.
- **Ví dụ:** Thợ săn có 4 máu. Lính súng bắn 3 + 3 ngay lượt đầu, giết nó trước khi nó bắn hàng sau của bạn.
- **Mạnh trước:** cả ba trùm chặng 1 (1,6 đến 2,0). **Yếu dần về cuối:** Nhà khoa học (1,1 đến 1,3), trận cuối (1,2). [Đo]
- **Điểm yếu thật:** không thẻ nào tăng sát thương cho súng, nên nó không lớn lên như bom và cào.
- **Biến hóa:** Não lính tốt hơn Não chó săn một chút (cộng 6%) [Đo]. Cần một thẻ dành cho đòn đơn mục tiêu, Hai não để bắn hai chỗ [Đoán].

### 10. Một con gánh
*Dồn mọi thứ vào một con, cả bầy còn lại nuôi nó.*

- **Bầy mẫu:** 1 con Đầu nát 2 + Thân béo 2 + Tay bom 2 + Chân cột, Khổng lồ và Đa chi thêm Tay bom 2, đứng ô trên cùng. Sau: 3 con Thân y tế + Tay kim tiêm.
- **Thẻ:** Chỉ thừa, Khí độc, Da dày.
- **Vì sao ăn khớp:** Khổng lồ nhân đôi máu của cả Thân lẫn Chân cột. Mọi đòn hàng trước dồn vào nó nên Đầu nát nổ nhiều nhất.
- **Ví dụ:** Thân béo + Chân cột + Khổng lồ = 22 máu, thêm Chỉ thừa cấp 1 là 26, trong khi zombie cơ bản có 4.
- **Mạnh trước:** đội khó (chặng 2: 4,2, chặng 3: 4,0). **Yếu trước:** Kẻ thả mẫu (1,6), trận cuối (1,3), Bình khí (1,5). [Đo]
- **Hợp cơ thể:** Bác sĩ điên, thắng 100 trên 100 run. [Đo]
- **Biến hóa:** Hai thân chồng thêm máu, Ký sinh thay cho bác sĩ, Nhịp đập đặt lên con gánh [Đoán].

## 4. Khối combo nhỏ để lắp vào lối khác

| Khối | Vì sao chạy |
|---|---|
| Khổng lồ + Đầu nát, Đầu chó hoặc Đầu y tá | Các đầu này không cần lượt nên tật "đi cuối vòng" mất tác dụng |
| Hai đầu: một đầu có điều kiện + Đầu lính | Có việc để làm khi điều kiện không xảy ra. Đây là khối mạnh nhất đã đo |
| Đa chi + thẻ cộng sát thương | Thẻ cộng vào từng tay, nên hai tay ăn thưởng hai lần |
| Quân đội + Chân nhện | Né đòn đầu rồi mới tới giáp, tổng cộng chặn hai đòn |
| Thân y tế + Tay kim tiêm | Hai con như vậy là đủ hệ Y tế |
| Dậy lần nữa + Đầu y tá | Con chết rồi sống lại vẫn tính là đã chết, và chết thêm lần nữa vẫn kích hoạt |

## 5. Vấn đề cân bằng và hướng chỉnh

Phần chỉnh dưới đây là đề xuất, chưa thử số. Tất cả chờ Phát chốt.

| Vấn đề | Bằng chứng [Đo] | Hướng thử [Đoán] |
|---|---|---|
| Đầu có điều kiện yếu hơn Đầu lính | 6 con giống nhau, Thân béo + Tay bom: Lính 2,05, Thường 1,71, Nát 1,06, Y tá 1,03, Chó 0,93 | Cho đầu có điều kiện cộng 1 sát thương, hoặc Đầu chó ra đòn lại ở vòng 4 và 7 |
| Hai đầu có thể quá mạnh nếu buff đầu | Mồi nổ 2,5 lên 5,1 | Buff đầu trước, rồi mới xem lại tật của Hai đầu |
| Khí độc là thẻ bắt buộc | Bỏ thẻ thì Vồ đầu trận và Trung đội mất 49% | Thêm thẻ cho đòn đơn mục tiêu, hơn là giảm Khí độc |
| Vồ đầu trận và Xe bọc thép | Bot thua 77% | Giữ, vì đây là khắc chế đúng ý. Cần chắc người chơi thấy trùm từ trận 5 |
| Bệnh xá, Bầy đói, Mồi nổ chết ở trận 4 | Thua trận 4 từ 39 đến 49% | Cho mảnh lõi rơi sớm hơn, hoặc giảm nhẹ Giám đốc và Con đầu đàn |
| Nửa sau run quá dễ | Bầy mẫu trước trận 12 thường chịu được địch trâu 2 đến 3,5 lần | Tăng độ khó chặng 3 sau khi thêm mảnh mới, đừng tăng trước |
| Não ít tác dụng | Bỏ Não chó săn: sức gần như không đổi ở cả ba lối | Cho Não thêm thưởng nhỏ như Não lính đang có |

**Mục tiêu đề xuất khi cân bằng:** mỗi lối thắng 40 đến 60% run với bot này, bot không theo lối dưới 30%, và mỗi lối có ít nhất một trùm sức dưới 1,2 cùng một trùm trên 2,0.

## 6. Chỗ GDD và code khác nhau, có ảnh hưởng tới build

| Chủ đề | GDD | Code lúc đo |
|---|---|---|
| Máu địch thường | Không đổi theo chặng | Thêm 5 ở chặng 2, thêm 14 ở chặng 3 |
| Trận cuối | Nhà khoa học 25 máu, đệ 10 đến 15 | Mỗi con thêm 30 |
| Tháo bộ phận | Hỏng 1 trong 3 phần, 3 lượt miễn phí, Gen luôn mất | Tháo tự do, không mất gì. Vì vậy đổi lối giữa run gần như miễn phí |
| Tay cấp 2 | Tăng 1 chỉ số | Riêng Tay vuốt được thêm 1 lần cào, nên ăn Móng bẩn mạnh hơn |
| Tay cưa | Làm đòn yếu đi 1 | Cộng dồn, đòn thấp nhất còn 1 |
| Tay kim tiêm | Đồng đội ít máu nhất | Chỉ chọn đồng đội đang mất máu, không tự hồi |
| Thẻ khả năng | 11 thẻ và 4 tiến hóa | 8 thẻ, chưa có tiến hóa |
| Bộ phận | 8 đầu, 8 thân, 8 tay (chưa tính Tay cưa), 5 chân, 9 gen | 5 đầu, 5 thân, 5 tay (chưa tính Tay cưa), 3 chân, 3 gen |

## 7. Đo bằng cách nào, và giới hạn

- Chạy trên bản sao riêng của `Scripts/Core`. Không sửa gì trong dự án.
- **Bot theo lối** mua, nhặt, ghép cấp và chọn thẻ theo bầy mẫu. Nó chỉ chọn trận khó khi ước lượng thắng từ 80%. Nó không né trùm khắc chế và không đổi lối giữa chừng.
- Ở trận 4 bot mới có 0 đến 28% mảnh lõi, ở trận 8 là 36 đến 87%, ở trận 12 là 69 đến 99%. Vì vậy tỉ lệ thắng run còn phụ thuộc nhiều vào mảnh thay thế. Ví dụ Vuốt xé: bầy mẫu thua Giám đốc nhà xác (0,6), nhưng bot không thua ông ta vì lúc đó vẫn dùng mảnh khác.
- Bầy mẫu do Claude tự xếp, giá mảnh không bằng nhau tuyệt đối (63 đến 87 Thịt trước trận 12). Chênh dưới khoảng 10% đừng coi là khác biệt.
- Các số "bỏ mảnh này thì mất bao nhiêu" đo ở tầm trận 11 tới trận cuối.
- Bot không phải người chơi. Độ vui và độ dễ hiểu phải chơi thử mới biết.
- **Khi thêm mảnh mới:** thử gắn nó vào 10 lối này trước. Mảnh tốt là mảnh làm một hai lối mạnh lên rõ, không phải làm cả mười lối cùng mạnh.
