# Spec accounts/03: Tìm và liệt kê tài khoản

**Module:** `accounts` · **Task:** 9 · **Use case:** UC-09 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 02

## Mục đích

Khách hàng xem danh sách tài khoản của mình; nhân viên tra cứu theo số tài khoản hoặc mã khách hàng.

## Một spec = một commit

- Code: `feat(accounts): search banking accounts`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(accounts): cover account search`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Accounts/Dtos/BankingAccountSummaryResponseDto.cs` | Mới |
| `BankingSystem.Api/Features/Accounts/BankingAccountRepository.cs` | `SearchAsync` |
| `BankingSystem.Api/Features/Accounts/BankingAccountService.cs, IBankingAccountService.cs` | `SearchAsync`: với `Customer`, ép `customerId` là của chính họ |
| `BankingSystem.Api/Features/Accounts/BankingAccountController.cs` | `GET /api/banking-accounts` |
| `docs/tests/accounts/account.md` | Thêm nhóm ca `LST`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Accounts/` | Test `LST-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/`; `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_account_search` · `@bank_account_number`, `@customer_id`, `@account_type`, `@status` · trả `vw_BankAccountSummary` (không có số dư) · lỗi 330000–330020

## Endpoint

`GET /api/banking-accounts?number=&customerId=&type=&status=&page=&size=` · `Customer`, `Employee`, `Admin`

## Quy tắc

- `Customer` chỉ thấy tài khoản của mình, kể cả khi gửi `customerId` của người khác.
- `Employee`, `Admin` không gửi `number` lẫn `customerId` → `400`.
- Phân trang và header `X-Total-Count` như các endpoint tìm kiếm khác.

## Tiêu chí nghiệm thu

- [ ] Khách hàng chỉ thấy tài khoản của mình trong danh sách

## Ca test

`docs/tests/accounts/account.md` (nhóm `LST`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
