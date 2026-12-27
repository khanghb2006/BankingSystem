# Spec users/06: Admin tạo hồ sơ nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Xong · **Phụ thuộc:** auth/10

## Mục đích

Bước 2 của việc tuyển nhân viên: gắn hồ sơ và cấp mã `EMP…` cho tài khoản đã tạo ở bước 1.

## Một spec = một commit

- Code: `feat(employees): create employee profile`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/CreateEmployeeRequestDto.cs, EmployeeResponseDto.cs` | Body (có `accountId`) và response đã che |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `CreateEmployeeProfileAsync`, `ToEmployee` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `CreateEmployeeProfileAsync`: `dob` tương lai → `400` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | Mới; `POST /api/employees` `[Authorize(Roles = "Admin")]` |
| `database/src/employee/employee_create_profile.sql` | Chỉ message của `82005` (đã sửa) |
| `BankingSystem.Tests/Features/Users/EmployeeProfileTests.cs` | Test EMP-xx |

## Không được sửa

- Tạo tài khoản (auth/10)
- `/me` của nhân viên (spec 07, 08)
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_create_profile` · `@account_id`, `@branch_id`, `@full_name`, `@dob`, `@gender`, `@citizen_id`, `@address`, `@position` · lỗi 82000–82007

## Endpoint

`POST /api/employees` · Admin

## Quy tắc

- `accountId` nằm trong body (Admin làm thay người khác).
- Email, số điện thoại, CCCD đã che; `employeeId`, `branchId` phải `.Trim()`.
- Đã có hồ sơ / CCCD trùng → `409`; tài khoản không hợp lệ hoặc chi nhánh sai → `404`.

## Tiêu chí nghiệm thu

- [x] Admin tạo hồ sơ → nhân viên đăng nhập được với vai trò `Employee`
- [x] Khách hoặc nhân viên gọi → `403`

## Ca test

`docs/tests/users/employee.md` (EMP-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
