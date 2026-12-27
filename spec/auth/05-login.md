# Spec auth/05: Đăng nhập và cấp JWT

**Module:** `auth` · **Task:** 4 · **Use case:** UC-02 · **Trạng thái:** Xong · **Phụ thuộc:** 04

## Mục đích

Kiểm tên đăng nhập và mật khẩu, ghi lịch sử đăng nhập, cấp JWT 60 phút (claim `sub`, `username`, `role`).

## Một spec = một commit

- Code: `feat(auth): login with jwt and login history`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/LoginRequestDto.cs, LoginResponseDto.cs` | Body và response (token + account) |
| `BankingSystem.Api/Features/Auth/AccountCredentials.cs` | Model nội bộ chứa `PasswordHash` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `GetCredentialsAsync`, `CreateLoginHistoryAsync` |
| `BankingSystem.Api/Features/Auth/Account/AccountService.cs, IAccountService.cs` | `LoginAsync`, `AuthenticateAsync`, `IssuedToken` |
| `BankingSystem.Api/Features/Auth/Account/AccountController.cs` | `POST login` (đọc IP và User-Agent) |
| `BankingSystem.Tests/Features/Auth/LoginTests.cs` | Test LOG-xx |

## Không được sửa

- Xác thực JWT cho request sau (spec 06)
- Chặn đăng nhập sai nhiều lần (Task 21)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_get_credentials` (`@username`), `dbo.sp_login_history_create` (`@account_id`, `@ip_address`, `@device`, `@login_status`)

## Endpoint

`POST /api/auth/login` · Guest

## Quy tắc

- Sai tên hoặc sai mật khẩu cùng một thông báo `401` (không dò được username).
- Tài khoản không `Active` → `403`.
- Mỗi lần thử trên tài khoản có thật để lại một dòng lịch sử; cắt IP ≤ 50, thiết bị ≤ 100 ký tự.
- Không trả `password_hash`.

## Tiêu chí nghiệm thu

- [x] Đúng thông tin + `Active` → `200` + token
- [x] Sai mật khẩu → `401`, lịch sử `Failed`
- [x] Tài khoản `Pending` bị từ chối

## Ca test

`docs/tests/auth/login.md` (LOG-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
