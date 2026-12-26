# Spec auth/01: Đăng ký tài khoản

**Module:** `auth` · **Task:** 3 · **Use case:** UC-01 · **Trạng thái:** Xong · **Phụ thuộc:** —

## Mục đích

Khách tạo tài khoản mới ở trạng thái `Pending`. Chưa đăng nhập được cho tới khi kích hoạt (spec 04).

## Một spec = một commit

- Code: `feat(auth): register endpoint with validation`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Auth/Dtos/RegisterRequestDto.cs` | Body + validation (username, email, phoneNumber, password) |
| `BankingSystem.Api/Features/Auth/Dtos/AccountResponseDto.cs` | Response không có hash |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `RegisterAsync` gọi proc |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationService.cs, IRegistrationService.cs` | `RegisterAsync`: băm mật khẩu bằng `PasswordHasher` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationController.cs` | `POST register` |
| `BankingSystem.Tests/Features/Auth/RegisterTests.cs` | Test REG-xx |

## Không được sửa

- OTP, kích hoạt, đăng nhập (spec 02 → 05)
- `Program.cs` (DI đã đăng ký từ Task 2)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_account_register` · `@username`, `@email`, `@phone_number`, `@password` (hash) · mã lỗi: mở file trong `database/src/account/auth/`

## Endpoint

`POST /api/auth/register` · Guest

## Quy tắc

- Luôn tạo `Customer` / `Pending`; client không chọn được `role`, `status`.
- `password` chỉ lưu dạng hash; override `ToString()` của request để không log mật khẩu.
- Username / email / số điện thoại trùng → `409`.

## Tiêu chí nghiệm thu

- [x] Đăng ký hợp lệ → `Pending`, giá trị lưu là hash khác mật khẩu gốc
- [x] Trùng username / email / số điện thoại → `409`

## Ca test

`docs/tests/auth/register.md` (REG-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
