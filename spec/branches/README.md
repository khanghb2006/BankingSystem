# Module: Chi nhánh (Branches)

**Feature:** `BankingSystem.Api/Features/Branches/`. Mỗi spec dưới đây là **một commit** với mục đích riêng, kèm danh sách file được đụng và không được sửa. Làm theo thứ tự số; spec sau phụ thuộc spec trước.

| Spec | Việc | Task | Trạng thái | Phụ thuộc |
|---|---|---|---|---|
| [01-branch-public-read](01-branch-public-read.md) | Xem danh sách và chi tiết chi nhánh | 2 | Xong | — |
| [02-branch-create](02-branch-create.md) | Admin mở chi nhánh | 8 | Chưa làm | 01 |
| [03-branch-update](03-branch-update.md) | Admin sửa thông tin chi nhánh | 8 | Chưa làm | 02 |
| [04-branch-update-status](04-branch-update-status.md) | Admin đóng hoặc mở lại chi nhánh | 8 | Chưa làm | 02 |
| [05-branch-summary](05-branch-summary.md) | Nhân viên xem tổng quan chi nhánh | 8 | Chưa làm | 01 |

Contract chung: [`docs/api/api_contract.md`](../../docs/api/api_contract.md). Ca test: [`docs/tests/`](../../docs/tests/README.md).
