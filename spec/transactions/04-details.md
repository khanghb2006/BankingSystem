# Spec transactions/04: Xem một giao dịch

**Module:** `transactions` · **Task:** 10 · **Use case:** UC-13 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 03

## Mục đích

Bên liên quan và nhân viên xem chi tiết một giao dịch.

## Một spec = một commit

- Code: `feat(transactions): view transaction details`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(transactions): cover transaction details`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Transactions/TransactionRepository.cs` | `GetByIdAsync` |
| `BankingSystem.Api/Features/Transactions/TransactionService.cs`, `ITransactionService.cs` | `GetByIdAsync`: `Customer` phải là người gửi hoặc người nhận |
| `BankingSystem.Api/Features/Transactions/TransactionController.cs` | `GET /api/transactions/{id}` |
| `docs/tests/transactions/transaction.md` | Thêm nhóm ca `TXD`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Transactions/` | Test `TXD-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/` và `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface ngoài bảng trên, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_transaction_get_details` · `@transaction_id` · trả `vw_TransactionDetails` · lỗi 220000

## Endpoint

`GET /api/transactions/{id}` · `Customer` (bên liên quan), `Employee`

## Quy tắc

- `Customer` xem được khi sở hữu tài khoản gửi hoặc tài khoản nhận; ngược lại → `403`.
- Không tồn tại → `404` / `220000`.
- Số tài khoản trong response luôn bị che (view đã làm).

## Tiêu chí nghiệm thu

- [ ] Người gửi, người nhận và nhân viên xem được
- [ ] Khách hàng không liên quan → `403`

## Ca test

`docs/tests/transactions/transaction.md` (nhóm `TXD`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
