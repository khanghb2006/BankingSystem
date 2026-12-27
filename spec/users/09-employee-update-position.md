# Spec users/09: Admin đổi chức vụ nhân viên

**Module:** `users` · **Task:** 7 · **Use case:** UC-06 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06, 07

## Mục đích

Admin đổi chức vụ của một nhân viên (vd `Teller` → `Loan Officer`). Chỉ đổi `position`; trạng thái và chi nhánh là spec 10, 11.

## Một spec = một commit

- Code: `feat(employees): admin changes employee position`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(employees): cover employee position change`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/UpdateEmployeePositionRequestDto.cs` | Mới; một trường `Position` `[Required, MaxLength(50)]` (khớp `@new_position VARCHAR(50)`). **Không** hard-code danh sách chức vụ: bảng `EmployeePosition` là nguồn sự thật, proc kiểm bằng `fn_employee_validate_position` |
| `BankingSystem.Api/Features/Users/Employees/EmployeeRepository.cs` | `UpdatePositionAsync`: gọi `dbo.sp_employee_update_position`, trả `EmployeeResponseDto` (dùng lại cách map của `CreateProfileAsync`) |
| `BankingSystem.Api/Features/Users/Employees/EmployeeService.cs, IEmployeeService.cs` | `UpdatePositionAsync`: chuyển tiếp xuống repository |
| `BankingSystem.Api/Features/Users/Employees/EmployeeController.cs` | `PUT {accountId:long}/position` `[Authorize(Roles = "Admin")]` |
| `docs/tests/users/employee.md` | Thêm nhóm ca `EPO` (đổi chức vụ) và cập nhật bảng ánh xạ tiêu chí; ghi **trước** khi viết test |
| `BankingSystem.Tests/Features/Users/EmployeePositionTests.cs` | Mới; test EPO-xx, viết sau khi API build xanh |

## Không được sửa

- Spec 10, 11 (trạng thái, chi nhánh) và các endpoint của chúng
- `GET me`, `PUT me`, `POST /api/employees` (spec 06, 07, 08) và `UpdateEmployeeRequestDto`, `CreateEmployeeRequestDto`, `EmployeeResponseDto`
- Proc `sp_employee_update_position` và hàm `fn_employee_validate_position`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` (mã `85000–85003` đã nằm trong dải `employee` của `SqlErrorCatalog`, không cần thêm).
- Thêm thư viện, interface, abstraction "để sau dùng".
- Regex chức vụ trong `CreateEmployeeRequestDto` (spec 06): ngoài phạm vi, nếu bỏ thì làm commit `refactor` riêng và sửa EMP-20.

## Proc

`dbo.sp_employee_update_position` · `@account_id BIGINT`, `@new_position VARCHAR(50)` · trả `vw_EmployeeDetails` (đúng 15 cột của `EmployeeResponseDto`, thêm cột `message`) · lỗi 85000–85003

| Mã | Ý nghĩa | HTTP (theo `SqlErrorCatalog`) |
|---|---|---|
| `85000` | `accountId` không tồn tại | `404` (message bắt đầu `Invalid`) |
| `85001` | Tài khoản không có role `Employee` | `409` |
| `85002` | Chức vụ không có trong bảng `EmployeePosition` | `404` (message `Invalid position.` chứa `Invalid`, theo `ApiExceptionHandler`) |
| `85003` | Không có hồ sơ nhân viên để cập nhật | `409` |

## Endpoint

`PUT /api/employees/{accountId}/position` · Admin · body `{ "position": "Loan Officer" }` · trả `ApiResponse<EmployeeResponseDto>` với `position` mới.

⚠ `api_contract.md` ghi `{id}` nhưng proc nhận `account_id`; chốt dùng `accountId` trong URL (cùng cách đặt tên với `CreateEmployeeRequestDto.AccountId`).

## Quy tắc

- Không có token → `401`; token `Employee` hoặc `Customer` → `403`.
- `position` thiếu, rỗng hoặc dài hơn 50 ký tự → `400` (`validation`).
- `position` không có trong bảng `EmployeePosition` → `404` / `85002`. Thêm chức vụ mới chỉ cần thêm một dòng vào bảng, API không đổi.
- `accountId` không tồn tại → `404` / `85000`; tài khoản không phải `Employee` → `409` / `85001`; chưa có hồ sơ → `409` / `85003`.
- Đổi sang đúng chức vụ đang giữ vẫn là `200` (proc không từ chối).
- Body có thêm `branchId`, `status`... bị bỏ qua.
- Không có endpoint Admin xem một nhân viên, nên "xem lại" làm bằng hai cách: `data.position` của response, và chính nhân viên đó đăng nhập rồi `GET /api/employees/me`.

## Tiêu chí nghiệm thu

- [ ] Admin đổi chức vụ → response có `position` mới; nhân viên đăng nhập `GET /me` thấy giá trị mới
- [ ] Nhân viên hoặc khách hàng gọi → `403`
- [ ] Chức vụ ngoài bảng `EmployeePosition` → `404` / `85002`; thiếu hoặc rỗng → `400`
- [ ] Các mã `85000`, `85001`, `85003` ra đúng HTTP và `domain = employee`

## Ca test

`docs/tests/users/employee.md` (nhóm mới `EPO`, test ở `EmployeePositionTests.cs`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
