# Spec accounts/01: Khách hàng mở tài khoản

**Module:** `accounts` · **Task:** 9 · **Use case:** UC-08 · **Trạng thái:** Chưa làm · **Phụ thuộc:** users/01

## Mục đích

Khách hàng mở tài khoản ngân hàng của chính mình. Đây là spec dựng khung feature `Accounts`.

## Một spec = một commit

- Code: `feat(accounts): customer opens banking account`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(accounts): cover account opening`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Accounts/Dtos/` | `CreateBankingAccountRequestDto` (`accountType`, `currency`), `BankingAccountResponseDto` |
| `BankingSystem.Api/Features/Accounts/BankingAccountRepository.cs` | `CreateAsync` |
| `BankingSystem.Api/Features/Accounts/BankingAccountService.cs, IBankingAccountService.cs` | `CreateAsync`: lấy `customerId` qua `ICustomerService.GetProfileAsync` |
| `BankingSystem.Api/Features/Accounts/BankingAccountController.cs` | `POST /api/banking-accounts` |
| `BankingSystem.Api/Program.cs` | Đăng ký Repository và Service |
| `docs/tests/accounts/account.md` | Thêm nhóm ca `OPN`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Accounts/` | Test `OPN-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/`; `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_account_create` · `@customer_id`, `@account_type`, `@currency` · trả `vw_BankAccountDetails` · lỗi 310000–310030

## Endpoint

`POST /api/banking-accounts` · `Customer` · `201`

## Quy tắc

- `customerId` lấy từ hồ sơ của chủ token, không nhận từ body. Chưa có hồ sơ → `404`.
- `accountType`: `Savings`, `Checking`, `Business`. `currency`: `USD`, `EUR`, `GBP`, `JPY`, `VND`. Sai → `400`.
- Số tài khoản là chuỗi 20 chữ số; tiền là chuỗi 2 chữ số lẻ; id `NCHAR` đã `.Trim()`.

## Tiêu chí nghiệm thu

- [ ] Mở tài khoản → `Active`, số dư `"0.00"`, số tài khoản 20 ký tự giữ số 0 đầu
- [ ] Nhân viên, Admin gọi → `403`

## Ca test

`docs/tests/accounts/account.md` (nhóm `OPN`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
