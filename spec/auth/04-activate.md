# Spec auth/04: Kích hoạt tài khoản

**Module:** `auth` · **Task:** 3 · **Use case:** UC-01 · **Trạng thái:** Xong · **Phụ thuộc:** 03

## Mục đích

Chuyển `Pending` → `Active` sau khi OTP `Register` đã verify; dùng xong OTP bị xoá.

## Một spec = một commit

- Code: `feat(auth): activate account endpoint`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/ActivateRequestDto.cs` | Body: `accountId` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `ActivateAsync` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationService.cs, IRegistrationService.cs` | `ActivateAsync` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationController.cs` | `POST activate` |
| `BankingSystem.Tests/Features/Auth/ActivateTests.cs` | Test ACT-xx |

## Không được sửa

- Đăng nhập (spec 05)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_activate` · `@account_id` · lỗi 110000 / 110010 / 110020

## Endpoint

`POST /api/auth/activate` · Guest

## Quy tắc

- Chưa verify OTP hoặc kích hoạt lần hai → `409` / `110010`.

## Tiêu chí nghiệm thu

- [x] OTP đúng + kích hoạt → `Active`
- [x] Bỏ qua OTP → `409`

## Ca test

`docs/tests/auth/activate.md` (ACT-xx), `docs/tests/auth/flow.md`

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
