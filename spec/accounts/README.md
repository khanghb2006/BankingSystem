# Module: Tài khoản ngân hàng (Accounts)

**Feature:** `BankingSystem.Api/Features/Accounts/`. Mỗi spec là một commit; làm theo thứ tự số.

| Spec | Việc | Task | Trạng thái | Phụ thuộc |
|---|---|---|---|---|
| [01-open-account](01-open-account.md) | Khách hàng mở tài khoản | 9 | Xong | users/01 |
| [02-account-details](02-account-details.md) | Xem chi tiết, kiểm quyền sở hữu | 9 | Xong | 01 |
| [03-account-search](03-account-search.md) | Tìm và liệt kê tài khoản | 9 | Xong | 02 |
| [04-account-status](04-account-status.md) | Nhân viên đổi trạng thái | 9 | Xong | 02 |

Contract chung: [`docs/api/api_contract.md`](../../docs/api/api_contract.md). Ca test: [`docs/tests/`](../../docs/tests/README.md).
