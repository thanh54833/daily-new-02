# Chuẩn config đi kèm hệ AGENTS.md

`AGENTS.md` chỉ là một phần; các file dưới đây làm cho nó **được nạp đúng và được ép bằng máy**. Skill này **kiểm và đề xuất**. Ngoại lệ là `.claude/rules/*.md` (#8): thuộc hệ AGENTS nên file mới được ghi thẳng như `AGENTS.md` lồng; file đã có thì `.proposed`. Hook, `settings*.json`, `Makefile`, CI chỉ đề xuất diff. Config cá nhân (`*.local.*`) không sửa.

## Checklist

| # | Mục | Chuẩn | Cách kiểm |
|---|---|---|---|
| 1 | Shim gốc | `CLAUDE.md` chỉ chứa `@AGENTS.md` (nếu đã có nội dung riêng của Claude thì chỉ thêm dòng import) | `cat CLAUDE.md` |
| 2 | Shim file lồng | Mỗi thư mục có `AGENTS.md` lồng có `CLAUDE.md` chứa `@AGENTS.md`; thiếu thì file lồng không được nạp theo yêu cầu | scorer cảnh báo; `/memory` |
| 3 | Một cổng verify | Một lệnh gộp (`make verify` hoặc script gốc) chạy mọi check; root `Commands` dẫn đúng lệnh đó | chạy lệnh, đọc output |
| 4 | CI cùng lệnh | Workflow chạy đúng các lệnh của #3; không lệnh riêng chỉ có ở CI | so `.github/workflows/*.yml` với `Makefile`/`package.json` |
| 5 | Ghim toolchain | `.python-version`, `.nvmrc`, `rust-toolchain`, `global.json`...; CI đọc đúng file này; lockfile + cài `--locked`/`npm ci` | CI log in đúng phiên bản |
| 6 | Hook format | `.claude/settings.json` (commit được) có `PostToolUse` matcher `Edit\|Write` chạy formatter; thất bại không chặn (`\|\| true`) | thử bằng file sai format |
| 7 | Hook verify (tuỳ chọn) | `Stop` hook thoát mã 2 để đưa agent quay lại sửa; chỉ khi check đủ nhanh, hoặc chỉ chạy phần app vừa sửa | theo tài liệu Claude Code best-practices |
| 8 | Rules theo `paths:` | Luật áp nhiều thư mục (testing, style theo đuôi file) ở `.claude/rules/*.md` có `paths:` | sửa một file khớp, xem rule nạp qua `/memory` |
| 9 | Hook Impeccable | Nếu cài, nằm ở `.claude/settings.local.json` do `impeccable` quản lý; không chép sang file chung | đọc file |
| 10 | Ignore | Dữ liệu cục bộ (`*.db`), thư mục công cụ (`.playwright-mcp/`) trong `.gitignore` | `git check-ignore -v` |
| 11 | CI an toàn | `permissions: {}` ở workflow + quyền riêng từng job; `persist-credentials: false`; action ghim SHA kèm comment phiên bản; `timeout-minutes`; Dependabot cho action và package | đọc workflow; zizmor nếu có |

## Mẫu `.claude/settings.json` cho hook format

```json
{
  "hooks": {
    "PostToolUse": [
      {
        "matcher": "Edit|Write",
        "hooks": [
          {
            "type": "command",
            "command": "f=$(jq -r '.tool_input.file_path // empty'); case \"$f\" in *.<đuôi>) cd \"$CLAUDE_PROJECT_DIR/<app>\" && <formatter> \"$f\" >/dev/null 2>&1 || true ;; esac",
            "timeout": 15,
            "statusMessage": "Formatting"
          }
        ]
      }
    ]
  }
}
```

Cần `jq`. Thử bằng cách chạy lệnh trong `command` với JSON `{"tool_input":{"file_path":"<file sai format>"}}` qua stdin và kiểm file đã được sửa.

## Quy tắc báo cáo

- Mục nào đã chạy/thử thì ghi "đã verify" kèm lệnh; mục chỉ đọc từ config ghi "đọc từ config, chưa chạy".
- Mục không áp dụng (repo không có CI, không dùng hook) ghi "không áp dụng", không tự tạo.
- Tạo mới hook, `settings.json`, `Makefile`, CI chỉ khi user đồng ý; file có sẵn thì đề xuất diff. Với `--use-proposed`, scorer coi `x.md.proposed` là đã tồn tại.
- Phát hiện ngoài phạm vi (vd `.gitignore` còn mục của stack cũ, `.claude/settings.local.json` chưa bị ignore) chỉ đưa vào report.
