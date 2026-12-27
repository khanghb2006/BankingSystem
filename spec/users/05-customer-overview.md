# Spec users/05: Nhân viên xem tổng quan khách hàng

**Module:** `users` · **Task:** 6 · **Use case:** UC-05 · **Trạng thái:** Xong · **Phụ thuộc:** 01

## Mục đích

Nhân viên xem số tài khoản ngân hàng và số thẻ của một khách.

## Một spec = một commit

- Code: `feat(users): customer overview for employee`
- Test (commit riêng, sau khi code xong và ca test đã ghi): `test(users): ...` theo mã ca

## Chỉ được đụng vào

| File | Việc làm |
|---|---|
| `BankingSystem.Api/Features/Users/Dtos/CustomerOverviewResponseDto.cs` | Tổng quan đã che |
| `BankingSystem.Api/Features/Users/Customers/CustomerRepository.cs` | `GetOverviewAsync` |
| `BankingSystem.Api/Features/Users/Customers/CustomerService.cs, ICustomerService.cs` | `GetOverviewAsync` |
| `BankingSystem.Api/Features/Users/Customers/CustomerController.cs` | `GET /api/customers/{customerId}/summary` |
| `BankingSystem.Tests/Features/Users/CustomerLookupTests.cs` | Test SUM-xx |

## Không được sửa

- Cho khách hàng gọi, kể cả của chính mình
- Mọi file `.sql` không nằm trong bảng trên (proc là nguồn sự thật, không đổi để chiều code).
- Mọi feature, spec và test khác; `Program.cs` và `Common/` nếu bảng trên không ghi.
- Thêm thư viện, interface, abstraction "để sau dùng".

## Proc

`dbo.sp_customer_get_summary` · `@customer_id` · lỗi 74000

## Endpoint

`GET /api/customers/{customerId}/summary` · Employee, Admin

## Quy tắc

- Khách hàng gọi (cả của người khác) → `403`.
- `customerId` không tồn tại → `404` / `74000`.

## Tiêu chí nghiệm thu

- [x] Khách gọi tổng quan của người khác → `403`

## Ca test

`docs/tests/users/customer.md` (SUM-xx)

## Tuân theo AGENTS.md

- §3 điều 1, 5, 6, 7; mở file `.sql` lấy đúng tên tham số (§3.5); constructor truyền thống và `m_` (§3.9).
- Thứ tự: spec → người dùng gõ code → ca test vào `docs/tests/` → test → `dotnet test` xanh → commit sau khi được đồng ý.
