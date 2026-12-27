# Spec users/09: Admin đổi chức vụ nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06

## Mục đích

Admin đổi chức vụ (vd `Teller` → `Loan Officer`).

## Một spec = một commit

- Code: `feat(employees): admin changes employee position`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/UpdatePositionRequestDto.cs` | Mới; `position` đúng một trong bốn giá trị |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `UpdateEmployeePositionAsync` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | Phương thức tương ứng |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT /api/employees/{accountId}/position` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm ca trước khi viết test |

## Không được sửa

- Spec 10, 11 (trạng thái, chi nhánh)
- Proc `sp_employee_update_position`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_update_position` · `@account_id`, `@new_position` · trả `vw_EmployeeDetails` · lỗi 85000–85003

## Endpoint

`PUT /api/employees/{accountId}/position` · Admin · ⚠ contract ghi `{id}` nhưng proc nhận `account_id`; chốt dùng `accountId` trong URL

## Quy tắc

- Nhân viên hoặc khách gọi → `403`.
- Chức vụ ngoài danh sách → `400`.

## Tiêu chí nghiệm thu

- [ ] Đổi chức vụ → xem lại thấy giá trị mới

## Ca test

`docs/tests/users/employee.md` (thêm nhóm ca mới)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
