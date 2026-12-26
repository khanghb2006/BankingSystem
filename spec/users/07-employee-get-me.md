# Spec users/07: Nhân viên xem hồ sơ của mình

**Module:** `users` · **Task:** 7 · **Use case:** UC-04 · **Trạng thái:** Xong · **Phụ thuộc:** 06

## Mục đích

Nhân viên xem hồ sơ của chính mình. Admin không xem được qua đường này.

## Một spec = một commit

- Code: `feat(employees): get own employee profile`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `GetEmployeeProfileAsync` (null khi 0 dòng) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `GetEmployeeProfileAsync`: ném `404` / `employee` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | Thêm `ICurrentUser` vào constructor; `GET me` `[Authorize(Roles = "Employee")]` |
| `BankingSystem.Tests/Features/Users/EmployeeMeTests.cs` | Test EPF-xx (sau khi code xong) |

## Không được sửa

- `CreateProfile` của spec 06
- `EmployeeResponseDto` (giữ 15 key, trừ khi chốt thêm `address`)
- Proc `sp_employee_get_profile`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_get_profile` · `@account_id` (0 dòng khi chưa có hồ sơ) · lỗi 83000 / 83001

## Endpoint

`GET /api/employees/me` · Employee

## Quy tắc

- `accountId` lấy từ `ICurrentUser`.
- Admin hoặc Customer gọi → `403`.
- Chưa có hồ sơ → `404` / `employee`.

## Tiêu chí nghiệm thu

- [x] Nhân viên xem hồ sơ của chính mình
- [x] Admin gọi `/me` → `403`

## Ca test

`docs/tests/users/employee.md` (EPF-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
