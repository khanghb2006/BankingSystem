# Spec users/12: Admin xem danh sách tóm tắt nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06

## Mục đích

Admin tìm nhân viên theo CCCD hoặc họ tên và chỉ thấy bản tóm tắt (không có hồ sơ chi tiết).

## Một spec = một commit

- Code: `feat(employees): admin searches employees`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/EmployeeSummaryResponseDto.cs` | Mới; mirror `vw_EmployeeSummary` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `SearchEmployeesAsync` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | Phương thức tương ứng: không tiêu chí → `400` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `GET /api/employees?citizenId=&fullName=` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm ca trước khi viết test |

## Không được sửa

- `EmployeeResponseDto` (không cho Admin xem hồ sơ chi tiết)
- Proc `sp_employee_search`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_search` · `@citizen_id`, `@full_name` · trả `vw_EmployeeSummary` · lỗi 84000

## Endpoint

`GET /api/employees` · Admin

## Quy tắc

- Email, số điện thoại, CCCD đã che (view lo).
- Khách và nhân viên gọi → `403`.

## Tiêu chí nghiệm thu

- [ ] Admin tìm theo CCCD hoặc họ tên → thấy kết quả tóm tắt

## Ca test

`docs/tests/users/employee.md` (thêm nhóm ca mới)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
