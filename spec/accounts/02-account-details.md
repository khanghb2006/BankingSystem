# Spec accounts/02: Xem chi tiết tài khoản

**Module:** `accounts` · **Task:** 9 · **Use case:** UC-09 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 01

## Mục đích

Chủ tài khoản và nhân viên xem chi tiết. Spec này thêm kiểm tra quyền sở hữu mà Task 10, 11, 13, 16 dùng lại.

## Một spec = một commit

- Code: `feat(accounts): view banking account details`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(accounts): cover account details and ownership`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Accounts/BankingAccountRepository.cs` | `GetByIdAsync` |
| `BankingSystem.Api/Features/Accounts/BankingAccountService.cs, IBankingAccountService.cs` | `GetByIdAsync`, `EnsureOwnedAsync(bankAccountId)` |
| `BankingSystem.Api/Features/Accounts/BankingAccountController.cs` | `GET /api/banking-accounts/{id}` |
| `docs/tests/accounts/account.md` | Thêm nhóm ca `DTL`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Accounts/` | Test `DTL-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/`; `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_account_get_details` · `@bank_account_id` · trả `vw_BankAccountDetails` · lỗi 320000 (`404`)

## Endpoint

`GET /api/banking-accounts/{id}` · `Customer` (chủ sở hữu), `Employee`

## Quy tắc

- Khách xem tài khoản của người khác → `403`.
- Tài khoản không tồn tại → `404`.

## Tiêu chí nghiệm thu

- [ ] Chủ tài khoản và nhân viên xem được
- [ ] Khách khác → `403`

## Ca test

`docs/tests/accounts/account.md` (nhóm `DTL`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
