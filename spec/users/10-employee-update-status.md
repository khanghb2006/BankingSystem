# Spec users/10: Admin đổi trạng thái nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06

## Mục đích

Admin chuyển nhân viên giữa `Active`, `On Leave`, `Resigned`.

## Một spec = một commit

- Code: `feat(employees): admin changes employee status`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/UpdateEmployeeStatusRequestDto.cs` | Mới; `status` đúng một trong ba giá trị |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `UpdateEmployeeStatusAsync` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | Phương thức tương ứng |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT /api/employees/{accountId}/status` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm ca trước khi viết test |

## Không được sửa

- Spec 09, 11
- Khoá tài khoản đăng nhập (`sp_admin_update_account_status`, Task 19)
- Proc `sp_employee_update_status`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_update_status` · `@account_id`, `@new_status` · trả `vw_EmployeeDetails` · lỗi 87000–87003

## Endpoint

`PUT /api/employees/{accountId}/status` · Admin

## Quy tắc

- Trạng thái ngoài danh sách → `400`.
- Đổi `status` nhân viên không đổi `status` tài khoản đăng nhập.

## Tiêu chí nghiệm thu

- [ ] Đổi trạng thái → xem lại thấy giá trị mới

## Ca test

`docs/tests/users/employee.md` (thêm nhóm ca mới)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
