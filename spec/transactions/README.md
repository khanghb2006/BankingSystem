# Module: Giao dịch (Transactions)

**Feature:** `BankingSystem.Api/Features/Transactions/`. Mỗi spec là một commit; làm theo thứ tự số.

| Spec | Việc | Task | Trạng thái | Phụ thuộc |
|---|---|---|---|---|
| [01-deposit](01-deposit.md) | Nhân viên nạp tiền | 10 | Chưa làm | accounts/02 |
| [02-withdraw](02-withdraw.md) | Khách hàng rút tiền | 10 | Chưa làm | 01 |
| [03-history](03-history.md) | Lịch sử giao dịch | 10 | Chưa làm | 02 |
| [04-details](04-details.md) | Xem một giao dịch | 10 | Chưa làm | 03 |

Contract chung: [`docs/api/api_contract.md`](../../docs/api/api_contract.md). Ca test: [`docs/tests/`](../../docs/tests/README.md).
