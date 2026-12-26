# Spec users/04: Nhân viên tìm khách hàng

**Module:** `users` · **Task:** 6 · **Use case:** UC-05 · **Trạng thái:** Xong · **Phụ thuộc:** 01

## Mục đích

Nhân viên tìm khách theo CCCD hoặc họ tên, nhận danh sách tóm tắt đã che.

## Một spec = một commit

- Code: `feat(users): search customers for staff`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/CustomerSummaryResponseDto.cs` | Dòng tóm tắt |
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `SearchAsync`, `ToCustomerSummary` |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | `SearchAsync`: không tiêu chí → `400` |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `GET /api/customers?citizenId=&fullName=` |
| `BankingSystem.Tests/Features/Users/CustomerLookupTests.cs` | Test SRC-xx |

## Không được sửa

- Tổng quan khách hàng (spec 05)
- Sửa proc để xử lý ký tự `%` `_` của `LIKE`
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_customer_search` · `@citizen_id`, `@full_name` (cả hai tùy chọn) · lỗi 75000

## Endpoint

`GET /api/customers` · Employee, Admin

## Quy tắc

- Khách hàng gọi → `403`.
- Phân trang bằng `Pagination.Slice`.

## Tiêu chí nghiệm thu

- [x] Nhân viên tìm theo CCCD hoặc họ tên → thấy kết quả
- [x] Khách hàng gọi tìm kiếm → `403`

## Ca test

`docs/tests/users/customer.md` (SRC-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7, 9; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
