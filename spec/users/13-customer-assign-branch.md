# Spec users/13: Nhân viên chuyển chi nhánh cho khách hàng

**Module:** `users` · **Task:** 7 · **Use case:** UC-05 · **Trạng thái:** Chưa làm · **Phụ thuộc:** 06, 07

## Mục đích

Nhân viên chuyển khách hàng sang chi nhánh khác. Proc cần mã nhân viên đang thao tác nên phải sau spec 06 và 07.

## Một spec = một commit

- Code: `feat(users): employee reassigns customer branch`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `AssignCustomerBranchAsync`; lấy mã `EMP…` của người gọi từ hồ sơ nhân viên |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | Phương thức tương ứng |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `PUT /api/customers/{customerId}/branch` `[Authorize(Roles = "Employee")]` |
| `docs/tests/users/customer.md` | Thêm ca trước khi viết test |

## Không được sửa

- Spec 11 (chuyển chi nhánh nhân viên)
- Cho Admin gọi nếu Admin không có mã nhân viên
- Proc `sp_customer_assign_branch`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_customer_assign_branch` · `@customer_id`, `@new_branch_id`, `@employee_id` · trả `vw_CustomerDetails` · lỗi 71000–71004

## Endpoint

`PUT /api/customers/{customerId}/branch` · Employee

## Quy tắc

- Khách không tồn tại → `404`; đã thuộc chi nhánh đó → `409` / `71003`.
- `@employee_id` lấy từ token, không từ body.

## Tiêu chí nghiệm thu

- [ ] Nhân viên chuyển khách sang chi nhánh khác → xem lại thấy chi nhánh mới

## Ca test

`docs/tests/users/customer.md` (thêm nhóm ca mới)

## Tuân theo AGENTS.md

- §3 điều 1, 2, 5, 6, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
