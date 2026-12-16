# Rubric

## 1. Điểm cơ học (script, /100)

`python3 scripts/score_agents.py <repo> [--json] [--min 85]`. Exit 0 khi ≥ min, 1 khi thấp hơn, 2 khi không có `AGENTS.md`.

| Nhóm | Điểm | Kiểm gì |
|---|---|---|
| `verifiable_refs` | 25 | Path, glob, `pnpm/npm/yarn/bun <script>`, `make <target>`, `@import` đều có thật |
| `budget` | 15 | Root ≤150 dòng (cứng 200), lồng ≤80 (cứng 120), ≤40.000 ký tự, chuỗi root→lá ≤16 KiB (cứng 32 KiB) |
| `placement` | 20 | Root có; file lồng ≥7 điểm, ≥5 dòng nội dung (không tính heading), có trong map của root; thư mục ≥7 điểm mà chưa có file bị trừ |
| `writing` | 20 | Không placeholder, không cụm chung chung, tỉ lệ lệnh cấm ≤35%, không lặp parent, không chép `DESIGN.md`/`PRODUCT.md` nguyên dòng |
| `interop` | 10 | Có `CLAUDE.md` thì root import `@AGENTS.md`; file lồng có shim |
| `fe_native` | 10 | Chỉ khi là repo FE: trỏ `PRODUCT.md`/`DESIGN.md`/surfaces, có `npx impeccable detect` hoặc script ghim chạy `impeccable detect` (vd `design:check`), có `/impeccable document`, có lệnh verify; nêu test-first/Superpowers **chỉ khi** repo có `docs/superpowers/` hoặc root nhắc Superpowers |

Thiếu `PRODUCT.md`/`DESIGN.md` báo `[error]` nhưng skill không tự viết hai file này nên không sửa được: ghi vào report là việc user phải làm (`/impeccable init`, `/impeccable document`).

Repo không phải FE: bỏ nhóm `fe_native`, điểm tính lại trên 90 và quy về 100. Hạng: ≥85 đạt; 70–84 cần sửa; <70 làm lại.

Thư mục ≥7 điểm không có `AGENTS.md` mà root Map nêu nó (hoặc glob cha `dir/*`) chỉ bị cảnh báo nhắc kiểm delta test, không trừ điểm; không nêu thì trừ 3.

Gotchas là ngoại lệ: tham chiếu trong mục có heading "Gotchas" không bị tính lỗi vì có thể nói về thứ hỏng hoặc chưa có. `--use-proposed` chấm `<file>.proposed` thay cho `<file>`.

Token là route HTTP hoặc slash command (`/api`, `/code-review`: bắt đầu bằng `/`, không có đuôi file) và token chỉ là đuôi file (`.py`) không tính là tham chiếu đường dẫn. `.vaults/skills` bị bỏ qua (skill bên thứ ba), phần còn lại của `.vaults` được quét.

Dòng trong script chỉ chứng minh path hay lệnh **tồn tại**, không chứng minh agent sẽ thấy hay hiểu nó.

## 2. Checklist judgment (người/agent đọc, mỗi mục pass hoặc sửa)

Script không bắt được nên phải đọc từng file:

1. **Non-inferable.** Agent giỏi đọc code, config, CI vẫn làm sai chỗ này? Không → xóa dòng.
2. **No-op.** Dòng mô tả điều model đã làm mặc định ("viết code sạch") → xóa cả câu.
3. **Harmful precision.** Luật có sai ở một task thường gặp không? Sai → viết kết quả cần đạt thay cho lệnh cấm.
4. **Paraphrase.** Dòng diễn đạt lại luật của `DESIGN.md`/`PRODUCT.md` (không giống nguyên văn nên script không bắt) → thay bằng dòng trỏ.
5. **Pointer wording.** Mỗi dòng trỏ nêu file đó là gì + khi nào mở, từ dẫn đầu là trigger.
6. **Enforcement over prose.** Điều lint/test/CI bắt được → chuyển sang công cụ rồi xóa prose.
7. **Don't kèm do.** Lệnh cấm còn lại có việc cần làm đi kèm.
8. **Tombstone.** Không có "trước đây", "đã bỏ", "deprecated" cho thứ không còn.
9. **Evidence.** Mỗi gotcha và lệnh truy ngược được tới file/dòng trong repo; lệnh chưa chạy được ghi là "đọc từ config". Không ghi sự kiện về máy của người viết ("công cụ X chưa cài trên máy này").
10. **Scope.** Mọi dòng của file lồng chỉ đúng trong thư mục của nó.
11. **Conflict.** Hai dòng ở hai file không thể cùng đúng → sửa, hoặc hỏi user nếu cần quyết định chính sách.
12. **Safe-write.** File có sẵn: có diff được duyệt, rule maintainer còn nguyên chữ (kể cả khi scorer báo lỗi trên dòng đó), ledger đủ.

13. **Một nhà.** Mỗi luật xuất hiện đúng một lần theo bảng Templates: lệnh/workflow ở root, stack ở file lồng, luật sửa file test ở rules testing. Luật testing lặp ở root và file lồng → giữ một chỗ.
14. **Config.** Đã duyệt `references/config.md`; mục thiếu được đề xuất hoặc ghi "không áp dụng", không tự tạo; mục đã chạy ghi kèm lệnh.
15. **Nối native.** Superpowers/Impeccable chỉ ghi phần riêng của repo (đường dẫn, lệnh, nhánh), không chép lại nội dung skill.

Lỗi trên dòng do maintainer viết (mục 8 tombstone, đường dẫn viết tắt...) không sửa chữ: ghi vào report. "Không còn lỗi" nghĩa là không còn lỗi trên dòng do bạn viết.

Một lỗi = một dòng cần sửa. Sửa xong chạy lại cả script lẫn checklist; tối đa 3 lượt, vẫn còn lỗi cần quyết định chính sách → STOP và hỏi user.
