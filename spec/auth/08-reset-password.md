# Spec auth/08: Đặt lại mật khẩu bằng OTP

**Module:** `auth` · **Task:** 5 · **Use case:** UC-03 · **Trạng thái:** Xong · **Phụ thuộc:** 03, 07

## Mục đích

Người quên mật khẩu đặt lại bằng OTP `PasswordReset` đã verify; không cần token.

## Một spec = một commit

- Code: `feat(auth): reset password with verified otp`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/ResetPasswordRequestDto.cs` | Body: `accountId`, `otpCode`, `newPassword` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `ResetPasswordAsync` |
| `BankingSystem.Api/Features/Auth/Password/PasswordService.cs, IPasswordService.cs` | `ResetPasswordAsync` |
| `BankingSystem.Api/Features/Auth/Password/PasswordController.cs` | `POST password/reset` (không `[Authorize]`) |
| `database/src/account/auth/` | Proc nhận thêm `@otp_code` (đã sửa ở task này) |
| `BankingSystem.Tests/Features/Auth/PasswordTests.cs` | Test RST-xx |

## Không được sửa

- Spec 07 (đổi mật khẩu)
- Cho phép đặt lại chỉ với `accountId` (lỗ hổng chiếm tài khoản)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_reset_password` · `@account_id`, `@otp_code`, `@new_password` (hash) · lỗi 150000 / 150010 / 150015

## Endpoint

`POST /api/auth/password/reset` · Guest

## Quy tắc

- Bắt buộc kèm mã đã verify; chưa verify, sai mã, hết hạn, dùng lại → `409` / `150010`.
- Mỗi lần verify chỉ dùng được một lần.

## Tiêu chí nghiệm thu

- [x] Đặt lại sau khi verify → đăng nhập được bằng mật khẩu mới
- [x] Chưa verify → bị từ chối

## Ca test

`docs/tests/auth/password.md` (RST-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
