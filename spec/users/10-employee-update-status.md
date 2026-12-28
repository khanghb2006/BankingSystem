# Spec users/10: Admin đổi trạng thái nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06, 07

## Mục đích

Admin chuyển nhân viên giữa các trạng thái làm việc (`Active`, `On Leave`, `Resigned`). Chỉ đổi `status` của hồ sơ nhân viên; không khoá tài khoản đăng nhập.

## Một spec = một commit

- Code: `feat(employees): admin changes employee status`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(employees): cover employee status change`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/UpdateEmployeeStatusRequestDto.cs` | Mới; một trường `Status` `[Required, MaxLength(20)]` (khớp `@new_status NVARCHAR(20)`). **Không** hard-code danh sách trạng thái: bảng lookup trạng thái nhân viên là nguồn sự thật, proc kiểm bằng `fn_employee_validate_status` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `UpdateStatusAsync`: gọi `dbo.sp_employee_update_status`, trả `EmployeeResponseDto` (dùng lại `ToEmployee`) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `UpdateStatusAsync`: chuyển tiếp xuống repository |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT {accountId:long}/status` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm nhóm ca `EST` và cập nhật bảng ánh xạ tiêu chí; ghi **trước** khi viết test |
| `BankingSystem.Tests/Features/Users/EmployeeStatusTests.cs` | Mới; test EST-xx, viết sau khi API build xanh |

## Không được sửa

- Spec 09, 11 và các endpoint của chúng
- `GET me`, `PUT me`, `POST /api/employees` và mọi DTO đã có
- Khoá tài khoản đăng nhập (`sp_admin_update_account_status`, Task 19)
- Proc `sp_employee_update_status` và hàm `fn_employee_validate_status`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` (mã `87000–87003` đã nằm trong dải `employee` của `SqlErrorCatalog`).
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_employee_update_status` · `@account_id BIGINT`, `@new_status NVARCHAR(20)` · trả `vw_EmployeeDetails` (thêm cột `message`) · lỗi 87000–87003

| Mã | Ý nghĩa | HTTP (theo `ApiExceptionHandler` và `SqlErrorCatalog`) |
|---|---|---|
| `87000` | `accountId` không tồn tại | `404` (message bắt đầu `Invalid`) |
| `87001` | Tài khoản không có role `Employee` | `409` |
| `87002` | Trạng thái không có trong bảng lookup | `404` (message `Invalid status.` chứa `Invalid`) |
| `87003` | Không có hồ sơ nhân viên để cập nhật | `409` |

## Endpoint

`PUT /api/employees/{accountId}/status` · Admin · body `{ "status": "On Leave" }` · trả `ApiResponse<EmployeeResponseDto>` với `status` mới.

## Quy tắc

- Không có token → `401`; token `Employee` hoặc `Customer` → `403`.
- `status` thiếu, rỗng hoặc dài hơn 20 ký tự → `400` (`validation`).
- `status` không có trong bảng lookup → `404` / `87002`. Thêm trạng thái mới chỉ cần thêm một dòng vào bảng, API không đổi.
- `accountId` không tồn tại → `404` / `87000`; không phải `Employee` → `409` / `87001`; chưa có hồ sơ → `409` / `87003`.
- Đổi sang đúng trạng thái đang giữ vẫn là `200` (proc không từ chối).
- Đổi `status` nhân viên **không** đổi `status` tài khoản đăng nhập: nhân viên `Resigned` vẫn đăng nhập được, việc khoá là Task 19.
- Body có thêm `branchId`, `position`... bị bỏ qua.
- Không có endpoint Admin xem một nhân viên, nên "xem lại" làm bằng hai cách: `data.status` của response, và chính nhân viên đó đăng nhập rồi `GET /api/employees/me`.

## Tiêu chí nghiệm thu

- [ ] Admin đổi trạng thái → response có `status` mới; nhân viên đăng nhập `GET /me` thấy giá trị mới
- [ ] Nhân viên hoặc khách hàng gọi → `403`
- [ ] Trạng thái ngoài bảng lookup → `404` / `87002`; thiếu hoặc rỗng → `400`
- [ ] Các mã `87000`, `87001`, `87003` ra đúng HTTP và `domain = employee`
- [ ] Trạng thái của tài khoản đăng nhập không đổi

## Ca test

`docs/tests/users/employee.md` (nhóm mới `EST`, test ở `EmployeeStatusTests.cs`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
