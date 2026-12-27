# Spec auth/03: Xác minh mã OTP

**Module:** `auth` · **Task:** 3 · **Use case:** UC-01, UC-03 · **Trạng thái:** Xong · **Phụ thuộc:** 02

## Mục đích

Đối chiếu mã OTP người dùng nhập; đúng thì OTP được đánh dấu đã verify.

## Một spec = một commit

- Code: `feat(auth): verify otp endpoint`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/VerifyOtpRequestDto.cs` | Body: `accountId`, `otpCode` (6 chữ số), `purpose` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `VerifyOtpAsync` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationService.cs, IRegistrationService.cs` | `VerifyOtpAsync` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationController.cs` | `POST otp/verify` |
| `BankingSystem.Tests/Features/Auth/VerifyTests.cs` | Test VER-xx |

## Không được sửa

- Kích hoạt tài khoản (spec 04)
- `SqlErrorCatalog.cs` (dải 121xxx–122xxx → `422` đã có)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_otp_verify` · `@account_id`, `@otp_code`, `@purpose`

## Endpoint

`POST /api/auth/otp/verify` · Guest

## Quy tắc

- Mã sai hoặc hết hạn → `422` / `otp`.
- Mã của tài khoản khác không dùng được.

## Tiêu chí nghiệm thu

- [x] OTP sai → `422`
- [x] OTP đúng → đã verify

## Ca test

`docs/tests/auth/verify.md` (VER-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
