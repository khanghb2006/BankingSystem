# Spec transactions/02: Khách hàng rút tiền

**Module:** `transactions` · **Task:** 10 · **Use case:** UC-10 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 01

## Mục đích

Khách hàng rút tiền từ tài khoản của chính mình, kể cả khi nhiều lệnh chạy cùng lúc vẫn không âm tiền.

## Một spec = một commit

- Code: `feat(transactions): customer withdraws money`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(transactions): cover withdrawal`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Transactions/Dtos/WithdrawRequestDto.cs` | Mới |
| `BankingSystem.Api/Features/Transactions/TransactionRepository.cs` | `WithdrawAsync` |
| `BankingSystem.Api/Features/Transactions/TransactionService.cs`, `ITransactionService.cs` | `WithdrawAsync`: gọi `EnsureOwnedAsync` trước khi rút |
| `BankingSystem.Api/Features/Transactions/TransactionController.cs` | `POST /api/transactions/withdraw` |
| `docs/tests/transactions/transaction.md` | Thêm nhóm ca `WDR`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Transactions/` | Test `WDR-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/` và `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface ngoài bảng trên, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_transaction_withdraw` · `@bank_account_id`, `@amount`, `@description` · trả `vw_TransactionDetails` · lỗi 270000, 270010, 270020

## Endpoint

`POST /api/transactions/withdraw` · `Customer` (chủ tài khoản)

Body: `bankAccountId`, `amount` (chuỗi), `description` (tuỳ chọn).

## Quy tắc

- Kiểm `amount` và `description` như spec 01.
- Tài khoản của người khác → `403`, qua `IBankingAccountService.EnsureOwnedAsync`.
- Rút vượt số dư khả dụng hoặc tài khoản không `Active` → `409` / `270020`.
- Không khoá thêm ở C#: proc kiểm số dư và trừ tiền trong cùng một câu `UPDATE`.

## Tiêu chí nghiệm thu

- [ ] Rút từ tài khoản của mình → số dư giảm đúng
- [ ] Rút từ tài khoản người khác → `403`, số dư không đổi
- [ ] Rút vượt số dư khả dụng → `409`, số dư không đổi
- [ ] Hai lệnh rút song song, tổng vượt số dư → đúng một lệnh thành công, số dư không âm

## Ca test

`docs/tests/transactions/transaction.md` (nhóm `WDR`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
