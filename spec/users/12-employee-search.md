# Spec users/12: Admin tìm nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Xong · **Phụ thuộc:** 06, 07

## Mục đích

Admin tìm nhân viên theo CCCD hoặc họ tên và chỉ thấy bản tóm tắt (không có hồ sơ chi tiết).

## Một spec = một commit

- Code: `feat(employees): admin searches employees`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(employees): cover employee search`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/EmployeeSummaryResponseDto.cs` | Mới; mirror 9 cột của `vw_EmployeeSummary`: `employee_id`, `full_name`, `position`, `branch_id`, `masked_email`, `masked_phone`, `masked_citizen_id`, `hired_at`, `status` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `SearchAsync` + `ToEmployeeSummary` (đặt cạnh `ToEmployee`) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `SearchAsync`: chuỗi trống coi như không gửi, không có tiêu chí nào → `400` (cùng cách với `CustomerService.SearchAsync`) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `GET /api/employees?citizenId=&fullName=&page=&size=` `[Authorize(Roles = "Admin")]`; phân trang bằng `Pagination.Slice`, tổng ở header `X-Total-Count` (cùng cách với `CustomerController.Search`) |
| `docs/tests/users/employee.md` | Thêm nhóm ca `ESR` và cập nhật bảng ánh xạ; ghi **trước** khi viết test |
| `BankingSystem.Tests/Features/Users/EmployeeSearchTests.cs` | Mới; test ESR-xx, viết sau khi API build xanh |

## Không được sửa

- `EmployeeResponseDto` (không cho Admin xem hồ sơ chi tiết)
- Spec 09, 10, 11 và các endpoint của chúng
- Proc `sp_employee_search` và view `vw_EmployeeSummary`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_search` · `@citizen_id VARCHAR(20)`, `@full_name NVARCHAR(100)` (cả hai tùy chọn) · trả `vw_EmployeeSummary` · lỗi 84000

CCCD khớp chính xác; họ tên khớp một phần (chứa chuỗi). Không có tiêu chí nào proc ném `84000` (`409`), nhưng Service chặn trước bằng `400`.

## Endpoint

`GET /api/employees?citizenId=&fullName=&page=&size=` · Admin · trả `ApiResponse<List<EmployeeSummaryResponseDto>>`. `page` mặc định `0`, `size` mặc định `20` (tối đa `100`), tổng số kết quả ở header `X-Total-Count`. Route `GET me` đã có không bị ảnh hưởng.

## Quy tắc

- Email, số điện thoại, CCCD đã che (view lo).
- Không có token → `401`; token `Employee` hoặc `Customer` → `403`.
- Không gửi tiêu chí nào (hoặc chỉ chuỗi rỗng) → `400` (`validation`).
- Không có kết quả → `200` với danh sách rỗng, không phải `404`.
- `employeeId` và `branchId` trả ra đã `.Trim()` (cột `NCHAR`).
- `X-Total-Count` đếm mọi kết quả khớp, không chỉ trang hiện tại.

## Tiêu chí nghiệm thu

- [x] Admin tìm theo CCCD hoặc họ tên → thấy kết quả tóm tắt
- [x] Khách hàng hoặc nhân viên gọi → `403`
- [x] Không có tiêu chí → `400`
- [x] Response không chứa email, số điện thoại, CCCD gốc
- [x] Phân trang: `size` giới hạn số dòng của trang, `X-Total-Count` là tổng

## Ca test

`docs/tests/users/employee.md` (nhóm mới `ESR`, test ở `EmployeeSearchTests.cs`)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
