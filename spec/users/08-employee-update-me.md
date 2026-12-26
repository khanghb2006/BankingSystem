# Spec users/08: Nhân viên sửa hồ sơ của mình

**Module:** `users` · **Task:** 7 · **Use case:** UC-04 · **Trạng thái:** Xong · **Phụ thuộc:** 07

## Mục đích

Nhân viên sửa một phần hồ sơ (họ tên, ngày sinh, giới tính, địa chỉ). Không đổi được chi nhánh, chức vụ, trạng thái, CCCD.

## Một spec = một commit

- Code: `feat(employees): update own employee profile`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/UpdateEmployeeRequestDto.cs` | Mới; mọi trường tùy chọn |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `UpdateEmployeeProfileAsync` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `UpdateEmployeeProfileAsync`: `dob` tương lai → `400` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT me` `[Authorize(Roles = "Employee")]` |
| `BankingSystem.Tests/Support/TestDatabase.cs` | Thêm `GetEmployeeAddressAsync` |
| `BankingSystem.Tests/Features/Users/EmployeeMeTests.cs` | Test EUP-xx |

## Không được sửa

- `GET me` của spec 07
- Proc `sp_employee_update_profile`
- Thêm `branchId`, `position`, `status`, `citizenId` vào DTO sửa
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_update_profile` · `@account_id`, `@full_name`, `@dob`, `@gender`, `@address` (NULL = giữ nguyên) · lỗi 86000–86003

## Endpoint

`PUT /api/employees/me` · Employee

## Quy tắc

- Không gửi trường nào → `409` / `86002`.
- Chưa có hồ sơ → `409` / `86003`.
- Body có thêm `branchId`, `position`... bị bỏ qua.

## Tiêu chí nghiệm thu

- [x] Nhân viên sửa hồ sơ của chính mình, xem lại thấy giá trị mới
- [x] Admin gọi → `403`

## Ca test

`docs/tests/users/employee.md` (EUP-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
