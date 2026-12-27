# Spec users/11: Admin chuyển chi nhánh cho nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06

## Mục đích

Admin chuyển nhân viên sang chi nhánh khác.

## Một spec = một commit

- Code: `feat(employees): admin assigns employee branch`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/AssignBranchRequestDto.cs` | Mới; `branchId` ≤ 10 ký tự (dùng chung cho spec 13) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `AssignEmployeeBranchAsync` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | Phương thức tương ứng |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT /api/employees/{accountId}/branch` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm ca trước khi viết test |

## Không được sửa

- Spec 09, 10
- Chuyển chi nhánh khách hàng (spec 13)
- Proc `sp_employee_assign_branch`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_assign_branch` · `@account_id`, `@new_branch_id` · trả `vw_EmployeeDetails` · lỗi 81000–81004

## Endpoint

`PUT /api/employees/{accountId}/branch` · Admin

## Quy tắc

- Chi nhánh không tồn tại → `404` (message `Invalid`); đã thuộc chi nhánh đó → `409` / `81003`.
- `branchId` `.Trim()` khi trả ra.

## Tiêu chí nghiệm thu

- [ ] Đổi chi nhánh → xem lại thấy chi nhánh mới

## Ca test

`docs/tests/users/employee.md` (thêm nhóm ca mới)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
