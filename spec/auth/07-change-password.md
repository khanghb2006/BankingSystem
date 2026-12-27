# Spec auth/07: Đổi mật khẩu

**Module:** `auth` · **Task:** 5 · **Use case:** UC-03 · **Trạng thái:** Xong · **Phụ thuộc:** 06

## Mục đích

Người đã đăng nhập đổi mật khẩu; chỉ tác động lên chủ token.

## Một spec = một commit

- Code: `feat(auth): change password`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/ChangePasswordRequestDto.cs, PasswordUpdatedResponseDto.cs` | Body (`oldPassword`, `newPassword` 8–128) và response không chứa mật khẩu |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `ChangePasswordAsync` |
| `BankingSystem.Api/Features/Auth/Password/PasswordService.cs, IPasswordService.cs` | `ChangePasswordAsync`: kiểm mật khẩu cũ bằng `VerifyHashedPassword`, chặn mật khẩu mới trùng cũ |
| `BankingSystem.Api/Features/Auth/Password/PasswordController.cs` | `POST password/change` |
| `BankingSystem.Tests/Features/Auth/PasswordTests.cs` | Test CHG-xx |

## Không được sửa

- Đặt lại mật khẩu bằng OTP (spec 08)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_change_password` · `@account_id`, `@old_password`, `@new_password` (đều là hash)

## Endpoint

`POST /api/auth/password/change` · mọi vai trò

## Quy tắc

- `accountId` lấy từ token, không từ body.
- Sai mật khẩu cũ hoặc mật khẩu mới trùng cũ → `409` / `account`.
- Mật khẩu không xuất hiện trong response hay log.

## Tiêu chí nghiệm thu

- [x] Đổi thành công → mật khẩu cũ không đăng nhập được, mới đăng nhập được
- [x] Sai mật khẩu cũ → bị từ chối

## Ca test

`docs/tests/auth/password.md` (CHG-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
