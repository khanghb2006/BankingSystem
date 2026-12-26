# Spec auth/10: Admin tạo tài khoản đăng nhập cho nhân viên

**Module:** `auth` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Xong · **Phụ thuộc:** 06

## Mục đích

Bước 1 của việc tuyển nhân viên: tài khoản `Employee` / `Active`, đăng nhập được ngay, không qua OTP. Hồ sơ nhân viên là bước 2 (users/06).

## Một spec = một commit

- Code: `feat(admin): create employee account`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(auth): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Admin/AdminController.cs` | Mới; `[Authorize(Roles = "Admin")]` trên cả class, route `api/admin` |
| `BankingSystem.Api/Features/Auth/AuthRepository.cs` | `CreateEmployeeAccountAsync` |
| `BankingSystem.Api/Features/Auth/Registration/RegistrationService.cs, IRegistrationService.cs` | `CreateEmployeeAccountAsync`: băm mật khẩu như đăng ký |
| `BankingSystem.Tests/Features/Auth/AdminEmployeeAccountTests.cs` | Test ADM-xx |

## Không được sửa

- `RegisterRequestDto`, `AccountResponseDto` (dùng lại, không đổi)
- Tạo hồ sơ nhân viên (users/06)
- Khoá / mở khoá tài khoản (Task 19)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_admin_create_employee_account` · `@username`, `@email`, `@phone_number`, `@password` (hash) · lỗi 170000 / 170010 / 170020 / 170030

## Endpoint

`POST /api/admin/employee-accounts` · Admin

## Quy tắc

- Proc luôn gán `Employee` / `Active`; trường `role`, `status` trong body bị bỏ qua.
- Khách hàng hoặc nhân viên gọi → `403`.
- Trùng username / email / số điện thoại → `409` / `admin`.

## Tiêu chí nghiệm thu

- [x] Admin tạo tài khoản → nhân viên đăng nhập được với vai trò `Employee`
- [x] Không phải Admin → `403`

## Ca test

`docs/tests/users/employee.md` (ADM-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
