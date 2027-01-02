# Spec transactions/01: Nhân viên nạp tiền

**Module:** `transactions` · **Task:** 10 · **Use case:** UC-10 · **Trạng thái:** Chưa làm · **Phụ thuộc:** accounts/02

## Mục đích

Giao dịch viên nạp tiền vào tài khoản của khách. Làm trước vì các spec sau cần tài khoản có tiền.

## Một spec = một commit

- Code: `feat(transactions): employee deposits money`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(transactions): cover deposit`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Transactions/Dtos/DepositRequestDto.cs` | Mới |
| `BankingSystem.Api/Features/Transactions/Dtos/TransactionResponseDto.cs` | Mới, theo `vw_TransactionDetails` |
| `BankingSystem.Api/Features/Transactions/TransactionRepository.cs` | Mới: `DepositAsync` |
| `BankingSystem.Api/Features/Transactions/TransactionService.cs`, `ITransactionService.cs` | Mới: `DepositAsync` |
| `BankingSystem.Api/Features/Transactions/TransactionController.cs` | Mới: `POST /api/transactions/deposit` |
| `BankingSystem.Api/Program.cs` | Đăng ký repository và service |
| `BankingSystem.Api/Common/DecimalAsStringConverter.cs` | Không nhận dấu phẩy khi đọc số tiền |
| `docs/tests/transactions/transaction.md` | Thêm nhóm ca `DEP`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Transactions/` | Test `DEP-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/` và `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface ngoài bảng trên, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_transaction_deposit` · `@bank_account_id`, `@amount`, `@description` · trả `vw_TransactionDetails` · lỗi 210000, 210010, 210020

## Endpoint

`POST /api/transactions/deposit` · `Employee`

Body: `bankAccountId`, `amount` (chuỗi), `description` (tuỳ chọn).

## Quy tắc

- `amount` phải lớn hơn 0 và tối đa 2 chữ số lẻ. `0`, âm, `100.005` → `400`, chưa chạm DB.
- `"1,5"` → `400`. Hiện converter đọc dấu phẩy là dấu ngăn hàng nghìn, nên `"1,5"` thành 15.
- `description` tối đa 255 ký tự.
- Mọi `Employee` được nạp; chưa kiểm chức vụ `Teller`.
- Tài khoản không `Active` → `409` / `210020`. Không tồn tại → `404` / `210000`.

## Tiêu chí nghiệm thu

- [ ] Nhân viên nạp `"1000000.00"` → số dư và số dư khả dụng tăng đúng 1.000.000
- [ ] Khách hàng, Admin gọi → `403`
- [ ] Số tiền sai → `400`, số dư không đổi

## Ca test

`docs/tests/transactions/transaction.md` (nhóm `DEP`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
