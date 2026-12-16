# AGENTS.md lồng nhau cho UI/UX: bám Impeccable, tái dùng component, đúng design system

> Ngày tổng hợp: 2026-12-16
> Nguồn chính: docs chính thức của [agents.md](https://agents.md), [Claude Code memory](https://code.claude.com/docs/en/memory), [Impeccable docs](https://impeccable.style/docs/context) và README repo Impeccable (đọc trực tiếp qua agent-reach). Phần cấu trúc và template là **tổng hợp của mình, chưa chạy thử** trên dự án thật.
> Chưa kiểm tra repo `daily-new` của bạn có `CLAUDE.md` hay không (xem mục 2, vì nó quyết định Claude có đọc `AGENTS.md` không).

## 1. Nguyên tắc cốt lõi

1. **Một nguồn sự thật cho thiết kế, AGENTS.md chỉ là bản đồ + luật.** Impeccable đã có hệ file riêng: `PRODUCT.md` (người dùng, mục tiêu), `DESIGN.md` (màu, font, component, luật thiết kế, token ở frontmatter), `.impeccable/surfaces/*.md` (quyết định từng trang), `.impeccable/design.json` (do công cụ sinh, không sửa tay). AGENTS.md **trỏ tới** các file này, không chép lại, nếu không sẽ lệch nhau.
2. **Lồng theo ranh giới trách nhiệm, không theo từng thư mục.** Mỗi file chỉ chứa thứ agent cần khi làm ở đó.
3. **Ngắn và kiểm chứng được.** Tài liệu Claude Code: nên dưới 200 dòng mỗi file; file dài làm giảm mức tuân thủ; hướng dẫn phải đủ cụ thể để kiểm ("dùng `Button` từ `@acme/ui`", không phải "giữ UI nhất quán"). Một hướng dẫn cộng đồng gợi ý file lồng khoảng 60–150 dòng.
4. **Chỉ dẫn là ngữ cảnh, không phải cưỡng chế.** Docs Claude Code nói rõ CLAUDE.md là context, không phải cấu hình bắt buộc. Muốn ép thì dùng máy: hook, detector, lint, CI (mục 5).
5. **Đừng mâu thuẫn giữa các tầng.** Spec agents.md nói "file gần nhất thắng", nhưng Claude Code nạp **cộng dồn** root và file con; nếu hai chỉ dẫn mâu thuẫn, Claude "có thể chọn tùy ý". Vì vậy file con chỉ **bổ sung**, không ghi đè luật gốc.

## 2. Claude Code nạp AGENTS.md thế nào (quan trọng)

Theo [docs](https://code.claude.com/docs/en/memory):
- Mặc định Claude **chỉ đọc `AGENTS.md` khi không có `CLAUDE.md`** (kể cả `.claude/CLAUDE.md`, `CLAUDE.local.md`) ở thư mục làm việc hoặc thư mục cha. `~/.claude/CLAUDE.md` toàn cục và `.claude/rules/` **không** tính, vẫn nạp cùng.
- Khi nạp: lúc bắt đầu phiên, mọi `AGENTS.md` từ thư mục làm việc đi lên; trong phiên, `AGENTS.md` của thư mục con nạp **khi Claude mở file ở đó bằng công cụ Read** và thư mục con đó không có `CLAUDE.md` riêng.
- Bên trong AGENTS.md dùng được import `@path`.
- Nếu dự án đã có `CLAUDE.md`: tạo `CLAUDE.md` chứa `@AGENTS.md` (giữ một file dùng chung cho mọi công cụ), hoặc đặt **Project instructions** = `claude-md-and-agents-md` trong `/config`.
- File con nạp theo yêu cầu có **giới hạn kích thước** (200K context: 40.000 ký tự; vượt thì Claude chỉ nhận phần đầu). Kiểm bằng `wc -m`.
- Sau `/compact`: file gốc được nạp lại; file lồng sẽ nạp lại khi cần.
- `/doctor prompt-audit` giúp tìm chỉ dẫn mâu thuẫn hoặc trỏ tới file không còn tồn tại.

**Hệ quả thiết kế:** nạp file con phụ thuộc vào việc Claude *đọc* một file trong thư mục đó. Docs không liệt kê việc *tạo file mới* trong thư mục trống là điều kiện nạp (suy luận của mình: component hoàn toàn mới có thể không kích hoạt file con). Vì vậy:
- Luật quan trọng nhất đặt ở **root AGENTS.md** (luôn nạp) và **`.claude/rules/*.md` có `paths:`** (nạp khi Read/Write/Edit file khớp, kể cả `cat` một file).
- File con dùng cho **chi tiết cục bộ** (quy ước của package), không dùng cho luật an toàn sống còn.

## 3. Cấu trúc đề xuất

```
repo/
├─ AGENTS.md                      # root: bản đồ + luật chung (≤ ~100 dòng)
├─ CLAUDE.md                      # tùy chọn: chỉ "@AGENTS.md" (+ phần riêng Claude)
├─ PRODUCT.md                     # Impeccable: /impeccable init
├─ DESIGN.md                      # Impeccable: /impeccable document (token ở frontmatter)
├─ .impeccable/
│  ├─ design.json                 # sinh tự động, không sửa tay
│  └─ surfaces/<route>.md         # quyết định từng trang (mode: Persuade/Operate/Read/Experience)
├─ .claude/rules/
│  ├─ ui-components.md            # paths: packages/ui/**, src/components/**
│  └─ ui-pages.md                 # paths: apps/**/src/{app,pages,routes}/**
├─ packages/
│  ├─ tokens/AGENTS.md            # quy tắc token
│  └─ ui/AGENTS.md                # quy tắc component dùng chung
└─ apps/web/AGENTS.md             # quy tắc xây trang, tái dùng, surfaces
```

Chỉ thêm AGENTS.md ở thư mục feature khi feature đó có quy ước thật sự riêng. Hơn 5–6 file thường là quá mức.

## 4. Template

### 4.1 Root `AGENTS.md`
```md
# AGENTS.md

## Bản đồ
- Sản phẩm/người dùng: @PRODUCT.md
- Hệ thống thiết kế (token, màu, font, component, luật): @DESIGN.md
- Quyết định từng trang: `.impeccable/surfaces/<route>.md` (đọc file của trang bạn đang làm)
- Component dùng chung: `packages/ui` (xem packages/ui/AGENTS.md)
- Token: `packages/tokens` (chỉ sửa khi được yêu cầu)

## Lệnh
- Test: `pnpm test` · Lint: `pnpm lint` · Typecheck: `pnpm typecheck`
- Quét thiết kế: `npx impeccable detect src/`
- Dev: `pnpm dev` (cần chạy để chụp màn hình)

## Quy trình UI (bắt buộc)
1. Đọc DESIGN.md và surface brief của trang trước khi viết UI.
2. Tìm component có sẵn trong `packages/ui` trước. Chỉ tạo mới khi không có.
3. Chỉ dùng token. Không màu hex, không px/rem thô, không font ngoài DESIGN.md.
4. Viết test hành vi trước (role/label, đủ state loading/empty/error/disabled, bàn phím, axe).
5. Sau mỗi thay đổi UI: chụp màn hình mobile + desktop, chạy `npx impeccable detect`, sửa tới khi sạch.
6. Chưa chạy test/lint/typecheck và đọc output thì không báo xong.

## Cấm
- Không `!important`, không style inline ngoài giá trị động.
- Không tự thêm thư viện UI/icon/font mới. Hỏi trước.
- Không sửa DESIGN.md hay token để "cho khớp" code; sửa code cho khớp hệ thống.

## Khi không chắc
Hỏi lại thay vì đoán. Ngoại lệ có chủ đích phải ghi lý do (xem `impeccable ignores`).
```

### 4.2 `packages/ui/AGENTS.md` (tái dùng component)
```md
# packages/ui

Luật bổ sung cho component dùng chung (không ghi đè AGENTS.md gốc).

## Trước khi tạo component
- Tìm trong `src/` và Storybook. Có component gần giống thì mở rộng variant, đừng nhân bản.
- Chỉ extract thành component chung khi cùng ý định xuất hiện từ 3 nơi trở lên; giống bề ngoài chưa đủ.
- Component không chứa tùy chọn cho nhu cầu tưởng tượng; chỉ variant/state mà nơi dùng thật sự cần.

## Quy ước
- API props nhất quán: `variant`, `size`, `disabled`, `asChild` (theo mẫu `Button`).
- Variant định nghĩa bằng cva; gộp class bằng tailwind-merge; chỉ dùng token.
- Primitive từ Radix/React Aria; không tự viết lại focus trap, dropdown, dialog.
- Mỗi component có: file test, story, ghi chú dùng (khi nào dùng variant nào).
- Export qua `index.ts`; không import sâu từ ngoài package.

## Xong khi
- Test hành vi + axe xanh; story đủ state; `npx impeccable detect packages/ui` sạch.
- Chuyển các nơi dùng cũ sang component mới, xóa bản trùng (không để song song).
```

### 4.3 `packages/tokens/AGENTS.md`
```md
# packages/tokens
- Nguồn sự thật cho màu, spacing, type, radius, motion. Định dạng: <DTCG JSON / CSS vars, điền theo dự án>.
- Không thêm token mới nếu token hiện có diễn đạt được. Cần thêm: đặt tên theo vai trò (`color.action.primary`), không theo giá trị (`blue-500`).
- Sau khi đổi token: chạy `/impeccable document` để làm mới DESIGN.md, rồi chạy visual regression.
```

### 4.4 `apps/web/AGENTS.md` (xây trang)
```md
# apps/web
- Mỗi trang có brief ở `.impeccable/surfaces/<route>.md`; chưa có thì tạo (mục đích, mode, hướng thiết kế) trước khi code.
- Mode quyết định cách thiết kế: Persuade (landing/pricing), Operate (dashboard/settings), Read (docs), Experience (portfolio).
- Trang mới bám các màn hình tương tự đã có và dùng lại control dùng chung; không đổi bản sắc thị giác.
- Dữ liệu: server state dùng TanStack Query / Server Component; không copy vào store client.
```

### 4.5 `.claude/rules/ui-components.md` (nạp theo đường dẫn, đáng tin hơn file con)
```md
---
paths:
  - "packages/ui/**/*.{ts,tsx}"
  - "apps/**/src/components/**/*.{ts,tsx}"
---
- Chỉ token, không giá trị thô. Dùng component từ `@acme/ui` trước khi viết mới.
- Mọi component có test hành vi + axe và đủ state.
- Chạy `npx impeccable detect <đường dẫn>` sau khi sửa.
```
(Thay `@acme/ui` và đường dẫn bằng của dự án.)

## 5. Cưỡng chế bằng máy (đừng chỉ tin vào chỉ dẫn)

- **Hook thiết kế của Impeccable**: quét mọi file UI mà agent sửa và trả kết quả trước khi agent báo xong; trình cài đặt thiết lập sẵn ([docs](https://impeccable.style/docs/hooks)). Có trên Claude Code, Codex, Copilot, Hermes, Pi.
- **CI**: `npx impeccable detect --sarif src/ > impeccable.sarif || test $? -eq 2` rồi upload bằng `github/codeql-action/upload-sarif`. Exit 2 = có phát hiện; exit 1 = không quét được (làm hỏng bước, đúng ý). Quét URL (`detect http://localhost:5173`) để bắt lỗi cần render như tương phản thấp.
- **Phát hiện lệch design system**: detector có mục "check against your design system" so với giá trị trong DESIGN.md. Ngoại lệ có chủ đích: `npx impeccable ignores add-value ... --reason "..."`; `--report-unused-ignores` bắt miễn trừ cũ.
- **ESLint** cấm màu/px thô và import sâu; **Storybook + axe**; **visual regression** (Playwright `toHaveScreenshot`).
- **`/impeccable doctor`** khi không rõ file ngữ cảnh nào lỗi thời; **`/doctor prompt-audit`** của Claude Code để tìm chỉ dẫn mâu thuẫn.
- Commit `PRODUCT.md`, `DESIGN.md`, `.impeccable/surfaces/` cùng code để cả team dùng chung ngữ cảnh.

## 6. Quy trình dùng cùng Impeccable (theo docs của họ)

1. `npx impeccable install` → `/impeccable init` (ghi `PRODUCT.md`) → `/impeccable document` (ghi `DESIGN.md`; đọc lại và sửa phần ghi nhầm "tai nạn" hoặc quyết định cũ).
2. Xây trang mới: nêu rõ "bám các màn hình hiện có và dùng lại control dùng chung". Impeccable không tự ý thay một giao diện đã nhất quán chỉ vì thiếu tài liệu.
3. Mẫu lặp lại: `/impeccable extract ...` (tìm quy ước, xác định tái dùng thật từ 3 chỗ, tạo bản dùng chung, **di chuyển và xóa bản cũ**, kiểm tra từng chỗ dùng).
4. Sau thay đổi được duyệt: làm mới `DESIGN.md`; nếu chỉ metadata cũ: `/impeccable document: refresh .impeccable/design.json ... Preserve DESIGN.md`.

## 7. Lỗi thường gặp

| Lỗi | Cách tránh |
|---|---|
| Dự án có `CLAUDE.md` nên Claude không đọc `AGENTS.md` | `CLAUDE.md` chỉ chứa `@AGENTS.md`, hoặc `/config` → `claude-md-and-agents-md` |
| Chép nội dung DESIGN.md vào AGENTS.md | Chỉ `@DESIGN.md` hoặc trỏ đường dẫn |
| File con quá dài, bị cắt phần cuối | Dưới giới hạn ký tự (40.000 với context 200K); tách thành rules có `paths:` |
| Luật sống còn chỉ nằm trong file con | Đưa lên root hoặc `.claude/rules` có `paths:` |
| Chỉ dẫn mơ hồ ("giữ UI đẹp") | Viết điều kiện kiểm được: "mọi màu từ token", "không `!important`" |
| Subagent không có ngữ cảnh | Docs: subagent bắt đầu không có chỉ dẫn dự án sẽ không có các file này; ghi đường dẫn DESIGN.md và `packages/ui` vào prompt từng task |
| Nhiều công cụ đọc `AGENTS.md` khác nhau (Zed lấy file đầu tiên, Codex nối từ root xuống) | Luật chung ở root; đừng dựa vào "file con ghi đè" |

## 8. Chưa xác minh

- Cấu trúc và template trên là suy ra từ docs, chưa kiểm thử thực tế (chưa đo tỉ lệ tuân thủ).
- Việc `Write` file mới trong thư mục trống có nạp `AGENTS.md` con hay không: docs chỉ nói về Read; nên thử và xem bằng `/memory`.
- Chưa đọc trang `hooks` và `detector` của Impeccable chi tiết ngoài phần README.
- Nguồn cộng đồng về độ dài file con (60–150 dòng) là một hướng dẫn đơn lẻ, không phải chuẩn.

## Nguồn

- [agents.md (spec chính thức)](https://agents.md)
- [Claude Code: How Claude remembers your project](https://code.claude.com/docs/en/memory)
- [Impeccable: context files](https://impeccable.style/docs/context)
- [Impeccable: work with a design system](https://impeccable.style/docs/design-system)
- [Impeccable: extract](https://impeccable.style/docs/extract)
- [Impeccable: docs index](https://impeccable.style/docs)
- [pbakaus/impeccable README](https://github.com/pbakaus/impeccable)
- [Nested AGENTS.md for monorepos (SSD Nodes)](https://www.ssdnodes.com/learn/nested-agents-md-for-monorepos)
- [Monorepo guidance for coding agents (Flavio Copes)](https://flaviocopes.com/monorepo-guidance-for-agents/)
- [Steering AI agents in monorepos with AGENTS.md (Datadog, DEV)](https://dev.to/datadog-frontend-dev/steering-ai-agents-in-monorepos-with-agentsmd-13g0)
- [AGENTS.md monorepos guide (Mintlify)](https://www.mintlify.com/agentsmd/agents.md/guides/monorepos)

## 9. Phụ lục: skill viết AGENTS.md được dùng nhiều (skills.sh, 2026-12-16)

Bảng xếp hạng theo lượt cài, truy vấn "agents.md" trên [skills.sh](https://www.skills.sh/?q=agents.md). Đọc nội dung `SKILL.md` qua raw GitHub hoặc trang skills.sh; chưa cài và chưa chạy thử.

| Hạng | Skill | Lượt cài | Phù hợp với bài toán UI lồng nhau |
|---|---|---|---|
| 1 | [github/awesome-copilot → create-agentsmd](https://www.skills.sh/github/awesome-copilot/create-agentsmd) | 13.5K | Sinh AGENTS.md **gốc** theo template (setup, test, style, PR). Chung chung, không xử lý lồng nhau hay design system; template dài hơn mức khuyến nghị. Đây cũng là skill `create-agentsmd` có sẵn trong phiên của bạn (cùng mô tả) |
| 2 | [getsentry/skills → agents-md](https://www.skills.sh/getsentry/skills/agents-md) | 8.4K | Quy trình kỷ luật: xem repo trước khi viết, dưới 60 dòng (tối đa 100), file lồng chỉ khi thư mục con có lệnh/luật khác, kiểm tra đường dẫn và lệnh có thật |
| 3-7 | callicrate (1.5K), open-mercato om-create-agents-md (1.4K), adobe ensure-agents-md (1.2K), mblode (1.1K), sentimony maintain-agents-md (949) | nhỏ | Chưa đọc; callicrate nhấn mạnh quy tắc dựa trên bằng chứng, phạm vi theo thư mục |
| - | [mattpocock/skills → writing-for-agents](https://www.skills.sh/mattpocock/skills/writing-for-agents) | 671.1K | Không riêng AGENTS.md: cách viết mọi tài liệu cho agent (skill, AGENTS.md/CLAUDE.md). Gồm "context pointer" (cách viết dòng trỏ tới tài liệu để agent mở đúng lúc), phân tầng thông tin, tiêu chí hoàn thành kiểm được |

Lưu ý khi dùng:
- Số lượt cài là chỉ báo phổ biến, không phải chất lượng. Không skill nào ở trên biết Impeccable hay design system của bạn.
- "File gần nhất thắng" trong skill Sentry đúng theo spec agents.md, nhưng Claude Code nạp cộng dồn; giữ file con chỉ bổ sung.
- Đọc toàn bộ SKILL.md trước khi cài. skills.sh có trang [Audits](https://www.skills.sh/audits); chưa kiểm tra.

Đề xuất ghép: `create-agentsmd` hoặc `getsentry/agents-md` để dựng khung và kiểm chứng đường dẫn/lệnh; `writing-for-agents` để viết dòng trỏ tới DESIGN.md, surfaces, packages/ui; phần luật thiết kế dùng template ở mục 4.
