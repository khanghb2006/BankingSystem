# Spec auth/02: Xin mã OTP

**Module:** `auth` · **Task:** 3 · **Use case:** UC-01, UC-03 · **Trạng thái:** Xong · **Phụ thuộc:** 01

## Mục đích

Sinh mã OTP theo mục đích (`Register`, `PasswordReset`). Response chỉ có `otpId`, `expiresAt`, không bao giờ có mã.

## Một spec = một commit

- Code: `feat(auth): request otp endpoint`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/RequestOtpDto.cs, OtpResponseDto.cs` | Body và response |
| `BankingSystem.Api/Features/Auth/IssuedOtp.cs` | Model nội bộ giữ mã OTP, không ra controller |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `GenerateOtpAsync` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationService.cs, IRegistrationService.cs` | `RequestOtpAsync`: chỉ ghi log mã ở môi trường Development |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationController.cs` | `POST otp` |
| `BankingSystem.Tests/Features/Auth/OtpTests.cs` | Test OTP-xx |

## Không được sửa

- Gửi OTP qua email / SMS thật (Task 21)
- Verify và kích hoạt (spec 03, 04)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_otp_generate_otpcode` · `@account_id`, `@purpose` · mã lỗi: `database/src/otp/`

## Endpoint

`POST /api/auth/otp` · Guest

## Quy tắc

- Yêu cầu OTP lần hai làm OTP lần một không còn dùng được.
- `otp_code` không nằm trong DTO trả ra (AGENTS §3.7).

## Tiêu chí nghiệm thu

- [x] Response chỉ có `otpId`, `expiresAt`
- [x] OTP lần 2 vô hiệu hoá OTP lần 1

## Ca test

`docs/tests/auth/otp.md` (OTP-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
