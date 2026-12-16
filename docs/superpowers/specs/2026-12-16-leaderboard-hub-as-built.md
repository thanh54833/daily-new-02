# Leaderboard Hub — spec as-built (back-sync từ code)

Ngày: 2026-12-16 · Trạng thái: **mô tả hiện trạng**, dựng ngược từ code ở commit `1d31c2b`. Không phải thiết kế mới.

## Cách đọc tài liệu này
- Mọi mục dưới đây đã được đối chiếu với code (đường dẫn kèm theo). Chỗ nào chỉ là suy luận thì ghi "(suy luận)".
- Thay thế phần "hiện trạng" của [spec gốc](./2026-12-16-leaderboard-hub-design.md) (viết cho API .NET). Spec gốc vẫn giữ giá trị về **ý định, non-goals, anti-goals**; các chi tiết .NET trong đó đã lỗi thời.
- Spec [migration Cloudflare](./2026-12-16-fastapi-cloudflare-migration-design.md) là hướng tương lai; tài liệu này mô tả bản chạy local hiện có và là mốc để so khi port.
- Không chạy được kiểm tra live với mạng thật trong lượt viết này; hành vi dưới đây là theo code và test (81 pytest, 30 vitest đều xanh).

## Ý định (giữ từ spec gốc)
Một nơi xem nhanh các bảng xếp hạng AI/dev. Một người dùng, chạy local, không đăng nhập. Tiêu chí số một: **thêm nguồn mới phải rẻ**. Anti-goal: thà báo lỗi còn hơn hiện số đoán; một nguồn hỏng không được làm hỏng nguồn khác.

## Kiến trúc hiện tại

```
apps/web (React)  --/api-->  apps/api (FastAPI)  --scheduler 60s-->  nguồn ngoài
                                   |
                             SQLite snapshots (apps/api/data/leaderboard.db)
```

Web không bao giờ gọi nguồn ngoài; chỉ đọc snapshot qua API. Scheduler chạy nền trong cùng process FastAPI (`lifespan` ở `app/main.py`).

## Mô hình dữ liệu (`app/leaderboards/models.py`, `store.py`)
- **Board key**: chuỗi ổn định `"<sourceId>/<boardId>"`, không dùng tiêu đề hiển thị.
- **BoardEntry**: `rank:int`, `name:str`, `value:float|None`, `unit:str`, `extra:dict[str,str]`.
- **Snapshot**: bất biến, không ghi đè. Trạng thái `OK` hoặc `ERROR`; snapshot lỗi cũng được ghi (thông báo cắt ở 500 ký tự).
- SQLite, hai bảng `snapshots` và `entries` (xoá dây chuyền), thời gian lưu dạng epoch mili giây UTC. Tạo bảng tự động khi khởi động, chưa có migration.
- **Giữ 30 ngày**; khi dọn luôn giữ snapshot `OK` mới nhất của mỗi board để thẻ không trống khi nguồn hỏng lâu (`SnapshotStore.prune`, `RETENTION` ở `scheduler.py`).

## Trạng thái thẻ (`status.py`)
| State | Điều kiện |
|---|---|
| `empty` | Chưa có snapshot nào |
| `error` | Snapshot lỗi mới hơn snapshot ok gần nhất (hoặc chưa có ok) |
| `stale` | Snapshot ok cuối cũ hơn **2× chu kỳ** của nguồn |
| `ok` | Còn lại |

Thẻ luôn hiển thị entry của snapshot **ok** gần nhất, kể cả khi state là `error`/`stale`; `error` chỉ có giá trị khi state là `error`.

## Lấy dữ liệu (`runner.py`, `scheduler.py`)
- Scheduler tick mỗi **60 giây**: nguồn nào chưa có snapshot hoặc đã quá chu kỳ thì chạy, rồi dọn snapshot quá hạn. Nên **API vừa khởi động sẽ lấy ngay** nguồn chưa có dữ liệu.
- `IngestionRunner.run`: lỗi bất kỳ (trừ huỷ) → ghi snapshot lỗi cho **mọi board của nguồn đó**. Board không có trong kết quả, hoặc kết quả rỗng, → snapshot lỗi riêng board đó ("Nguồn không trả bảng này" / "Nguồn trả bảng rỗng").
- Mỗi nguồn có một `asyncio.Lock`; nếu đang lấy (do scheduler hoặc refresh tay) thì lần gọi sau **bị bỏ qua**, không xếp hàng.
- Mọi parser ném `SourceParseError` khi dữ liệu lệch dạng mong đợi (đủ cột, đủ số dòng tối thiểu, đọc được giá trị); không suy đoán.

## Nguồn hiện có
Chu kỳ là mặc định, ghi đè bằng `LEADERBOARD_INTERVAL_MINUTES_<NGUỒN>` (`config.py`).

| Nguồn (`id`) | Board key | Cách lấy | Chu kỳ | Đơn vị | Ngưỡng kiểm tra |
|---|---|---|---|---|---|
| OpenCode Data (`opencode`) | `opencode/top-models-week`, `opencode/top-models-day` | JSON `opencode.ai/data/index.json` | 3h | tokens | cần mục `leaderboard`, đọc được ít nhất một giá trị tokens |
| OpenRouter (`openrouter`) | `openrouter/top-models` | Parse HTML trang rankings, mục "Top models today, as text" | 6h | tokens | tiêu đề cột `Rank, Model, Author, Tokens`; ≥10 dòng |
| LMArena (`arena`) | `arena/text-overall`, `arena/webdev-overall` | Dataset Hugging Face `lmarena-ai/leaderboard-dataset` (CC BY 4.0), category `overall`, 100 dòng | 6h | elo (kèm `extra.ci`) | ≥5 dòng; có retry |
| GitHub (`github`) | `github/stars` | API `repos/{repo}` cho từng repo cấu hình | 6h | stars | 404 → lỗi chỉ tên repo; 403/429 → báo hết quota |
| Artificial Analysis (`artificialanalysis`) | `artificialanalysis/intelligence` | API v2 `language/models/free`, header `x-api-key`, có phân trang | 6h | score | ≥5 model có Intelligence Index. **Chỉ bật khi có key** |

Lý do dùng dataset Hugging Face thay vì arena.ai: arena.ai chặn bằng Cloudflare. Artificial Analysis: bắt buộc ghi nguồn, chỉ dùng nội bộ; **chưa kiểm chứng live** (cần key), parser dựng theo OpenAPI công bố.

## API (`app/leaderboards/endpoints.py`, prefix `/api`)

| Route | Hành vi |
|---|---|
| `GET /api/leaderboards` | Danh sách thẻ, mỗi thẻ tối đa **10 entry** |
| `GET /api/leaderboards/{sourceId}/{boardId}` | Một thẻ, đủ entry; 404 ProblemDetails nếu không có |
| `POST /api/leaderboards/{sourceId}/refresh` | Lấy ngay một nguồn, trả các thẻ của nguồn đó |
| `GET /api/ping`, `GET /health` | Kiểm tra sống (`ping` trả `status` và `time`) |

`refresh` có ba lớp bảo vệ: chỉ client **loopback** (403 nếu không), từ chối `Origin` không phải loopback (chặn trang lạ gọi chéo), **cooldown 1 phút/nguồn** (429 kèm `Retry-After`, `cooldown.py`). Thứ tự kiểm tra: loopback → origin → nguồn tồn tại (404) → cooldown.

Lỗi trả `application/problem+json` (RFC 9457) qua `app/problem.py`; lỗi không bắt được thành 500 không lộ chi tiết. CORS mở cho `CORS_ORIGINS` (mặc định `http://localhost:5173`).

### Hợp đồng JSON (camelCase)
Khai báo ở `app/leaderboards/schemas.py`, kiểu TS ở `apps/web/src/features/leaderboards/useLeaderboards.ts`, test `test_card_json_shape_matches_web_contract`.

```
BoardCard { key, sourceId, sourceName, title, state, fetchedAt|null, error|null, entries[] }
EntryDto  { rank, name, value|null, unit, extra{string:string} }
```

## Web (`apps/web/src/features/leaderboards`)
- Trang `LeaderboardsPage`: gom thẻ theo nguồn (`groupBySource`), mỗi nguồn một `section` có heading và số bảng; `SiteHeader` có nav neo (`#source-<id>`) và dải trạng thái `API status` (gọi `/api/ping`).
- `BoardCard`: mặc định **5 dòng**; "Xem thêm" gọi `GET /api/leaderboards/{key}` lấy đủ entry, nếu lỗi thì **rơi về 10 dòng đã có**. Dòng giá trị `null` hiển thị `—`.
- State hiển thị: loading (`role=status`), lỗi cả trang (`role=alert`), `empty` ("Chưa có dữ liệu"), `error` (thông báo lỗi nguồn + vẫn liệt kê dòng cũ nếu có), `stale` ("Dữ liệu cũ").
- Dữ liệu tự làm mới mỗi **5 phút** (`refetchInterval`); thời gian "cách đây" tính theo `dataUpdatedAt`.
- `format.ts`: rút gọn K/M/B/T, `elo` làm tròn nguyên; xử lý tràn đơn vị (999.95K → 1M).
- `SourceCredits` (footer): link nguồn và ghi chú giấy phép (LMArena CC BY 4.0; Artificial Analysis "chỉ dùng nội bộ"). **Thêm nguồn mới phải thêm vào đây.**
- **Không có nút làm mới trong UI**: refresh tay chỉ qua `curl` (AGENTS.md ghi cách làm).

## Cấu hình (`config.py`)
`LEADERBOARD_DB_PATH`, `LEADERBOARD_SCHEDULER_ENABLED` (test tắt), `LEADERBOARD_GITHUB_REPOS` (CSV; mặc định 7 repo AI), `LEADERBOARD_GITHUB_TOKEN`, `LEADERBOARD_ARTIFICIAL_ANALYSIS_API_KEY`, `LEADERBOARD_INTERVAL_MINUTES_<NGUỒN>`, `CORS_ORIGINS`. Secret là biến môi trường, không commit.

## Test
- API: parser theo fixture `tests/fixtures` (không mạng), endpoint với nguồn giả và đồng hồ giả (`create_app(sources, store, clock)`), `filterwarnings=error`. Gồm cả các ca bảo mật của refresh (loopback, origin, cooldown) và 500 không lộ chi tiết.
- Web: Vitest + Testing Library, mock `fetch`; phủ loading/empty/error/stale/null/gom nguồn/mở rộng/dự phòng khi detail lỗi.

## Chênh lệch so với spec gốc
| Spec gốc nói | Hiện trạng |
|---|---|
| API .NET, `BackgroundService`, EF Core | FastAPI, `asyncio` task trong `lifespan`, `sqlite3` thuần |
| Bản đầu 2 nguồn (OpenCode, OpenRouter); arena hoãn | 5 nguồn; arena làm qua dataset Hugging Face |
| Brief `/impeccable shape` + `PRODUCT.md` trước khi code | Đã có `.impeccable/surfaces/leaderboards.md` (nội dung chưa đối chiếu ở đây) |
| "Thẻ top 5–10, bấm xem đủ" | Thẻ thu gọn 5 dòng, mở rộng lấy đủ từ endpoint chi tiết |
| Cooldown refresh 1 phút, chỉ localhost | Đúng như vậy, thêm kiểm tra `Origin` |
| Cấu hình chu kỳ ở `appsettings.json` | Biến môi trường |

## Khoảng trống và rủi ro đã thấy trong code (chưa sửa)
1. **Cooldown ghi nhận trước khi chạy**: `try_acquire` đặt mốc ngay cả khi `run` bị bỏ qua vì nguồn đang bận, nên một refresh "trống" vẫn khoá nguồn 1 phút. (suy luận từ `endpoints.py` + `runner.py`, chưa có test)
2. **Nguồn lỗi một phần**: lỗi ở một board của nguồn nhiều board (OpenCode, Arena) chỉ đánh dấu board đó khi `fetch` vẫn trả được các board còn lại; nếu `fetch` ném lỗi thì cả nguồn lỗi.
3. **Trạng thái `stale` dùng chu kỳ cấu hình hiện tại**, không phải chu kỳ lúc lấy; đổi biến môi trường làm đổi state ngay.
4. **Không có tin tức, đổi hạng/xu hướng, tách nhóm "mức dùng" và "benchmark"** (đã nêu ở `AGENTS.md`); dữ liệu snapshot đủ để thêm sau.
5. **Chưa deploy**: SQLite cần đĩa bền và scheduler cần tiến trình chạy liên tục — chính lý do của spec Cloudflare.
6. Nút làm mới ở UI chưa có dù brief gốc nhắc "làm mới dữ liệu".

## Việc nên làm tiếp theo (đề xuất, chưa quyết)
- Chốt hoặc bỏ spec Cloudflare; spec này là baseline hành vi cần giữ khi port (ngưỡng parser, 4 state, giữ 30 ngày, cooldown, hợp đồng JSON).
- Thêm test cho rủi ro 1 nếu muốn coi đó là lỗi; hoặc ghi rõ là hành vi chủ ý.
- Đánh dấu spec gốc "đã thay phần hiện trạng bởi as-built".
