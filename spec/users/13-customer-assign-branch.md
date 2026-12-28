# Spec users/13: Nhân viên chuyển chi nhánh cho khách hàng

**Module:** `users` · **Task:** 7 · **Use case:** UC-05 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06, 07, 11

## Mục đích

Nhân viên chuyển khách hàng sang chi nhánh khác. Proc cần mã nhân viên đang thao tác (`EMP…`), nên spec này phải sau 06 và 07; DTO `AssignBranchRequestDto` lấy từ spec 11.

## Một spec = một commit

- Code: `feat(customers): employee reassigns customer branch`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(customers): cover customer branch assignment`

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `AssignBranchAsync`: gọi `dbo.sp_customer_assign_branch` với `@customer_id`, `@new_branch_id`, `@employee_id`; trả `CustomerResponseDto` (dùng lại cách map đã có) |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | `AssignBranchAsync`: lấy mã `EMP…` của người gọi qua `IEmployeeService.GetProfileAsync` (đi qua interface, không gọi `EmployeeRepository`, AGENTS §3.4), rồi gọi repository |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `PUT {customerId}/branch` `[Authorize(Roles = "Employee")]`; truyền `ICurrentUser.AccountId` xuống Service |
| `docs/tests/users/customer.md` | Thêm nhóm ca `CBR` và cập nhật bảng ánh xạ; ghi **trước** khi viết test |
| `BankingSystem.Tests/Features/Users/CustomerBranchTests.cs` | Mới; test CBR-xx, viết sau khi API build xanh |

`AssignBranchRequestDto` dùng lại của spec 11, không tạo mới. `Program.cs` không cần sửa vì `IEmployeeService` đã được đăng ký.

## Không được sửa

- Spec 11 (chuyển chi nhánh nhân viên) và `EmployeeController`
- Cho Admin gọi (Admin không có mã nhân viên; `[Authorize(Roles = "Employee")]` chặn bằng `403`)
- Proc `sp_customer_assign_branch`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` (mã `71000–71004` đã nằm trong dải `customer` của `SqlErrorCatalog`).
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_customer_assign_branch` · `@customer_id NCHAR(10)`, `@new_branch_id NCHAR(10)`, `@employee_id NCHAR(10)` · trả `vw_CustomerDetails` (thêm cột `message`) · lỗi 71000–71004

| Mã | Ý nghĩa | HTTP (theo `ApiExceptionHandler` và `SqlErrorCatalog`) |
|---|---|---|
| `71000` | Khách hàng không tồn tại | `404` (message `Invalid customer_id...`) |
| `71001` | Mã nhân viên không tồn tại | `404` (khó xảy ra vì mã lấy từ hồ sơ của token) |
| `71002` | Chi nhánh không tồn tại | `404` (message `Invalid new_branch_id...`) |
| `71003` | Khách đã thuộc chi nhánh đó | `409` |
| `71004` | Không cập nhật được | `409` |

## Endpoint

`PUT /api/customers/{customerId}/branch` · Employee · body `{ "branchId": "BR00000002" }` · trả `ApiResponse<CustomerResponseDto>` với chi nhánh mới.

## Quy tắc

- `@employee_id` lấy từ hồ sơ của người giữ token, không từ body hay URL.
- Nhân viên chưa có hồ sơ → `404` / `employee` (từ `GetProfileAsync`).
- Không có token → `401`; token `Customer` hoặc `Admin` → `403`.
- `branchId` thiếu, rỗng hoặc dài hơn 10 ký tự → `400`.
- Khách không tồn tại → `404` / `71000`; chi nhánh không tồn tại → `404` / `71002`; trùng chi nhánh hiện tại → `409` / `71003`.
- Id `NCHAR` trả ra đã `.Trim()`.

## Tiêu chí nghiệm thu

- [ ] Nhân viên chuyển khách sang chi nhánh khác → xem lại thấy chi nhánh mới
- [ ] Khách hàng hoặc Admin gọi → `403`
- [ ] Khách hoặc chi nhánh không tồn tại → `404`; trùng chi nhánh → `409` / `71003`

## Ca test

`docs/tests/users/customer.md` (nhóm mới `CBR`, test ở `CustomerBranchTests.cs`)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 4, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
