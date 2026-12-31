# Spec accounts/04: Nhân viên đổi trạng thái tài khoản

**Module:** `accounts` · **Task:** 9 · **Use case:** UC-09 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 02

## Mục đích

Nhân viên đóng băng, mở lại hoặc đóng tài khoản.

## Một spec = một commit

- Code: `feat(accounts): employee updates account status`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(accounts): cover account status change`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Accounts/Dtos/UpdateBankingAccountStatusRequestDto.cs` | Mới |
| `BankingSystem.Api/Features/Accounts/BankingAccountRepository.cs` | `UpdateStatusAsync` |
| `BankingSystem.Api/Features/Accounts/BankingAccountService.cs, IBankingAccountService.cs` | `UpdateStatusAsync` |
| `BankingSystem.Api/Features/Accounts/BankingAccountController.cs` | `PUT /api/banking-accounts/{id}/status` |
| `docs/tests/accounts/account.md` | Thêm nhóm ca `STS`, ghi trước khi viết test |
| `BankingSystem.Tests/Features/Accounts/` | Test `STS-xx`, viết sau khi API build xanh |

## Không được sửa

- Mọi file `.sql` (proc là nguồn sự thật).
- Mọi feature, spec và test khác; `Common/`; `Program.cs` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_bank_account_update_status` · `@bank_account_id`, `@new_status` · trả `vw_BankAccountDetails` · lỗi 340000–340020

## Endpoint

`PUT /api/banking-accounts/{id}/status` · `Employee`, `Admin`

## Quy tắc

- `status`: `Active`, `Frozen`, `Closed`. Sai → `400`.
- Proc **không** chặn chuyển `Closed` về `Active`, không kiểm số dư khi đóng và không ghi `closed_at`: cần chốt trước khi làm spec này.

## Tiêu chí nghiệm thu

- [ ] Nhân viên đóng băng → `Frozen`
- [ ] Khách hàng tự đổi trạng thái → `403`

## Ca test

`docs/tests/accounts/account.md` (nhóm `STS`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
