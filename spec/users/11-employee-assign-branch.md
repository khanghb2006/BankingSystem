# Spec users/11: Admin chuyển chi nhánh cho nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Xong · **Phụ thuộc:** 06, 07

## Mục đích

Admin chuyển nhân viên sang chi nhánh khác. `AssignBranchRequestDto` được tạo ở spec này và dùng lại cho spec 13.

## Một spec = một commit

- Code: `feat(employees): admin assigns employee branch`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(employees): cover employee branch assignment`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/AssignBranchRequestDto.cs` | Mới; một trường `BranchId` `[Required, MaxLength(10)]` (khớp `NCHAR(10)`). Không kiểm chi nhánh tồn tại ở DTO: proc kiểm bằng `fn_branch_validate_id` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `AssignBranchAsync`: gọi `dbo.sp_employee_assign_branch`, trả `EmployeeResponseDto` (dùng lại `ToEmployee`, đã `.Trim()` `branchId`) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `AssignBranchAsync`: chuyển tiếp xuống repository |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT {accountId:long}/branch` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm nhóm ca `EBR` và cập nhật bảng ánh xạ tiêu chí; ghi **trước** khi viết test |
| `BankingSystem.Tests/Support/TestDatabase.cs` | Thêm `CreateBranchAsync`: gọi `dbo.sp_branch_create` để có chi nhánh thứ hai (seed chỉ có `BR00000001`, `POST /api/branches` thuộc Task 8) |
| `BankingSystem.Tests/Features/Users/EmployeeBranchTests.cs` | Mới; test EBR-xx, viết sau khi API build xanh |

## Không được sửa

- Spec 09, 10 và các endpoint của chúng
- Chuyển chi nhánh khách hàng (spec 13)
- `GET me`, `PUT me`, `POST /api/employees` và mọi DTO đã có
- Proc `sp_employee_assign_branch`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` (mã `81000–81004` đã nằm trong dải `employee` của `SqlErrorCatalog`).
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_assign_branch` · `@account_id BIGINT`, `@new_branch_id NCHAR(10)` · trả `vw_EmployeeDetails` (thêm cột `message`) · lỗi 81000–81004

| Mã | Ý nghĩa | HTTP (theo `ApiExceptionHandler` và `SqlErrorCatalog`) |
|---|---|---|
| `81000` | `accountId` không tồn tại | `404` (message bắt đầu `Invalid`) |
| `81001` | Tài khoản không có role `Employee` | `409` |
| `81002` | Chi nhánh không tồn tại | `404` (message `Invalid branch ID.`) |
| `81003` | Nhân viên đã thuộc chi nhánh đó | `409` |
| `81004` | Không có hồ sơ nhân viên để cập nhật | `409` |

## Endpoint

`PUT /api/employees/{accountId}/branch` · Admin · body `{ "branchId": "BR00000002" }` · trả `ApiResponse<EmployeeResponseDto>` với `branchId` mới.

## Quy tắc

- Không có token → `401`; token `Employee` hoặc `Customer` → `403`.
- `branchId` thiếu, rỗng hoặc dài hơn 10 ký tự → `400` (`validation`).
- Chi nhánh không tồn tại → `404` / `81002`; đã thuộc chi nhánh đó → `409` / `81003`.
- `accountId` không tồn tại → `404` / `81000`; không phải `Employee` → `409` / `81001`; chưa có hồ sơ → `409` / `81004`.
- `branchId` trả ra đã `.Trim()` (cột `NCHAR`).
- "Xem lại": `data.branchId` của response, và chính nhân viên đó đăng nhập rồi `GET /api/employees/me`.

## Tiêu chí nghiệm thu

- [x] Admin đổi chi nhánh → response có `branchId` mới; nhân viên `GET /me` thấy chi nhánh mới
- [x] Nhân viên hoặc khách hàng gọi → `403`
- [x] Chi nhánh không tồn tại → `404` / `81002`; trùng chi nhánh hiện tại → `409` / `81003`
- [x] `branchId` không còn khoảng trắng thừa

## Ca test

`docs/tests/users/employee.md` (nhóm mới `EBR`, test ở `EmployeeBranchTests.cs`). Cần một chi nhánh thứ hai ngoài `BR00000001`: kiểm seed trước khi viết ca.

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
