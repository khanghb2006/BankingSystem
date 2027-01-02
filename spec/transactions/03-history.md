# Spec transactions/03: Lịch sử giao dịch

**Module:** `transactions` · **Task:** 10 · **Use case:** UC-13 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 02

## Mục đích

Khách hàng xem lịch sử tài khoản của mình, nhân viên tra cứu lịch sử của mọi tài khoản.

## Một spec = một commit

- Code: `feat(transactions): list transaction history`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(transactions): cover transaction history`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Transactions/Dtos/TransactionSummaryResponseDto.cs` | Mới, theo `vw_TransactionSummary` |
| `BankingSystem.Api/Features/Transactions/TransactionRepository.cs` | `SearchAsync` |
| `BankingSystem.Api/Features/Transactions/TransactionService.cs`, `ITransactionService.cs` | `SearchAsync`: với `Customer`, gọi `EnsureOwnedAsync` |
| `BankingSystem.Api/Features/Transactions/TransactionController.cs` | `GET /api/transactions` |
| `database/src/bank_transaction/bank_transaction_search.sql` | Chỉ thêm `ORDER BY` (xem Quy tắc) |
| `docs/tests/transactions/transaction.md` | Thêm nhóm ca `HIS`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Transactions/` | Test `HIS-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` khác ngoài file ghi ở bảng trên.
- Mọi feature, spec và test khác; `Common/` và `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface ngoài bảng trên, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_transaction_search` · `@bank_account_id`, `@transaction_type`, `@status`, `@from_date`, `@to_date` · trả `vw_TransactionSummary` · lỗi 240000–240030

## Endpoint

`GET /api/transactions?bankAccountId=&type=&status=&fromDate=&toDate=&page=&size=` · `Customer` (chủ tài khoản), `Employee`

## Quy tắc

- `bankAccountId` bắt buộc.
- `type`, `status` đúng chuỗi trong lookup; sai → `400`.
- `fromDate` sau `toDate` → `400`, chặn ở API (để proc ném lỗi "Invalid ..." thì thành `404`).
- Phân trang và header `X-Total-Count` như các endpoint tìm kiếm khác.
- Mới nhất trước: proc chưa có `ORDER BY` nên thứ tự giữa các trang không bảo đảm; thêm `ORDER BY created_at DESC, transaction_id DESC` (chốt lại trước khi làm).

## Tiêu chí nghiệm thu

- [ ] Lọc được theo loại, trạng thái, khoảng ngày, có phân trang
- [ ] Xem lịch sử tài khoản người khác → `403`

## Ca test

`docs/tests/transactions/transaction.md` (nhóm `HIS`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
