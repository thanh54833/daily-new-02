# Surface brief: Leaderboards (trang tổng quan)

Mode: **Operate** (xem nhanh, quét bằng mắt). Platform: web. Fidelity: production screen, có tương tác tối thiểu (làm mới dữ liệu, mở rộng thẻ).

## Job và audience
Chủ repo mở trang để thấy top của mọi bảng xếp hạng trong một lượt cuộn, và biết ngay thẻ nào mới / cũ / lỗi.

## Outcome và proof
- Hành động chính: quét các thẻ; không có hành động chính kiểu CTA. (Nếu cần nút gold: một nút "Làm mới" cho cả trang là hành động duy nhất, tối đa một.)
- Dữ liệu thật từ `GET /api/leaderboards`: bảng top 10 mỗi board; không bịa số, không placeholder như thật.

## Hướng đã chọn (kế thừa, không phát minh)
- Authority: `DESIGN.md` hiện có (PCB / bản vẽ kỹ thuật), không thêm token, font, màu. Không shadow, không gradient, không card bo tròn.
- Cấu trúc: header strip + title block như hiện tại; dưới là lưới thẻ `.panel` (1.5px silk-2). Header thẻ `.panel-h`: bên trái nhãn nguồn (mono, `jref` màu gold cho mã nguồn), bên phải thời điểm cập nhật. Tiêu đề board là heading condensed uppercase.
- Dòng dữ liệu: bảng ngữ nghĩa (`<table>`/`<ol>`), cột Rank (mono), Name (body, cắt dòng bằng ellipsis, `title` đầy đủ), Value (mono, căn phải, định dạng 84.6T / 3.8K; null → "—"). Hàng kẻ 1px `trace`. Hover nền `mask-hi`.
- Cam "net" chỉ cho tín hiệu: trạng thái `error` và `stale` (nhãn + viền dấu), không dùng trang trí. Gold chỉ cho nút làm mới (nếu có) và focus ring.

## Trạng thái
- loading: thẻ khung với dòng giữ chỗ tối giản, vùng `role="status"` "Đang tải bảng xếp hạng…".
- empty (board chưa có snapshot): "Chưa có dữ liệu" + dòng phụ "Nguồn sẽ được lấy tự động".
- ok: thời điểm cập nhật tương đối ("12 phút trước"), `<time dateTime>` + `title` tuyệt đối.
- stale: vẫn hiện entry; nhãn "Dữ liệu cũ" màu net-text kèm thời điểm.
- error: `role="alert"` với thông báo lỗi của nguồn; nếu có entry cũ thì vẫn hiện bên dưới, mờ nhẹ không dưới ngưỡng tương phản.
- lỗi cả request: một `role="alert"` ở đầu trang; không xoá dữ liệu đã có.

## Layout / responsive
- Desktop (≥1100): lưới 2–3 cột `minmax(320px,1fr)`; mobile (<640): một cột, thẻ full width, số liệu không tràn ngang (Name ellipsis, Value không xuống dòng).
- Thẻ hiện 5 dòng đầu, nút "Xem thêm" mở tới 10 (client-side, không gọi API thêm). Giữ chiều cao thẻ ổn định để lưới không nhảy khi dữ liệu về.
- Thứ tự thẻ theo thứ tự API (nguồn rồi board).

## Ranh giới và anti-goals
- Không biểu đồ, không đổi hạng/xu hướng, không lọc/tìm kiếm ở bản này.
- Không hiển thị số đoán khi lỗi; không giấu lỗi.
- Không đụng tới token trong `index.css` (chỉ thêm class dùng biến sẵn có).

## Ràng buộc
React 19 + TanStack Query, component thuần (React Compiler), test theo role/label, a11y: thứ tự đọc đúng, focus ring gold, tương phản đạt AA, `prefers-reduced-motion` tôn trọng (không animation bắt buộc).

## Mở cho builder
Tên class cụ thể, thứ tự cột trên mobile nếu hẹp, cách thể hiện skeleton (không shimmer).
